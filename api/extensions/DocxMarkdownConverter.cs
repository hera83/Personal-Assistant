using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Piece = api.Extensions.MarkdownText.Piece;

namespace api.Extensions;

/// <summary>
/// Et Word-dokument (.docx) som Markdown (step 53), læst med Open XML SDK. Overskrifter (typografierne Overskrift/Heading 1-6 og Titel: har
/// dokumentet en titel, bliver den # og overskrifterne ## og nedefter), fed, kursiv, overstreget, links, linjeskift i et afsnit, punkt- og nummererede
/// lister i flere niveauer, tabeller (første række som overskrift), citater, kodeblokke (typografien Kode og skrifter som Courier), sidskift som ---
/// og tekst i tekstbokse. Sidehoveder, sidefødder, kommentarer, indholdsfortegnelser og slettet tekst (ændringsmarkeringer) kommer ikke med, og billeder
/// og fodnoter står som en advarsel. Ren hjælper: den læser kun den stream, den får, som skal kunne søges i.
/// </summary>
public static partial class DocxMarkdownConverter
{
    private static readonly string[] MonospaceFonts =
        ["courier", "consolas", "monospace", " mono", "lucida console", "monaco", "menlo", "cascadia", "source code", "typewriter", "fixedsys"];

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue)
    {
        try
        {
            using var document = WordprocessingDocument.Open(stream, false);
            var main = document.MainDocumentPart;
            return main?.Document?.Body is not { } body
                ? new MarkdownConversionResult()
                : new Converter(main, maxChars).Run(body);
        }
        catch (Exception ex) when (ex is not (ConversionException or OperationCanceledException))
        {
            throw MarkdownText.OfficeFailure(stream, "Word-filen", ex);
        }
    }

    private enum Kind
    {
        Normal,
        Heading,
        Title,
        Quote,
        Code,
        Toc
    }

    /// <summary>Formateringen, som afsnittets typografi giver hele afsnittet. Overskrifter og citater får ingen fed og kursiv fra typografien.</summary>
    private sealed record ParagraphStyle(bool Bold, bool Italic, bool Strike, bool Code, bool KeepFormatting);

    private sealed class Converter
    {
        private readonly MainDocumentPart _main;
        private readonly MarkdownText.Writer _writer;
        private readonly Dictionary<string, Style> _styles;
        private readonly Dictionary<int, int[]> _counters = [];
        private readonly MarkdownText.ListState _list = new();
        private readonly List<string> _quote = [];
        private readonly List<string> _code = [];
        private bool _inList;
        private bool _hasTitle;
        private int _images;
        private int _footnotes;

        public Converter(MainDocumentPart main, int maxChars)
        {
            _main = main;
            _writer = new MarkdownText.Writer(maxChars);
            _styles = main.StyleDefinitionsPart?.Styles?.Elements<Style>()
                .Where(x => x.StyleId?.Value is not null)
                .GroupBy(x => x.StyleId!.Value!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase) ?? new Dictionary<string, Style>(StringComparer.OrdinalIgnoreCase);
        }

        public MarkdownConversionResult Run(Body body)
        {
            _hasTitle = body.Descendants<Paragraph>().Any(x => Classify(x).Kind == Kind.Title && x.InnerText.Trim().Length > 0);
            Blocks(body.ChildElements);
            FlushPending();

            List<string> warnings = [];
            if (_images > 0)
            {
                warnings.Add($"{MarkdownText.Count(_images, "billede", "billeder")} blev ikke med.");
            }

            if (_footnotes > 0)
            {
                warnings.Add($"{MarkdownText.Count(_footnotes, "fodnote", "fodnoter")} blev ikke med.");
            }

            return _writer.Finish(warnings);
        }

        // ----- Blokke -----

        private void Blocks(IEnumerable<OpenXmlElement> elements)
        {
            foreach (var element in elements)
            {
                if (_writer.IsFull)
                {
                    return;
                }

                switch (element)
                {
                    case Paragraph paragraph:
                        ParagraphBlock(paragraph);
                        break;
                    case Table table:
                        TableBlock(table);
                        break;
                    case SdtBlock sdt:
                        Blocks(sdt.SdtContentBlock?.ChildElements ?? (IEnumerable<OpenXmlElement>)[]);
                        break;
                    case CustomXmlBlock custom:
                        Blocks(custom.ChildElements);
                        break;
                }
            }
        }

        /// <summary>Citater og kodeblokke samles over flere afsnit og skrives, når noget andet kommer.</summary>
        private void FlushPending()
        {
            if (_quote.Count > 0)
            {
                Emit(MarkdownText.Quote(string.Join("\n\n", _quote)));
                _quote.Clear();
            }

            if (_code.Count > 0)
            {
                Emit(MarkdownText.Fence(string.Join('\n', _code)));
                _code.Clear();
            }
        }

        private void Emit(string block)
        {
            _writer.Block(block);
            _list.Reset();
            _inList = false;
        }

        private void EmitListItem(string item)
        {
            if (_inList)
            {
                _writer.Line(item);
            }
            else
            {
                _writer.Block(item);
            }

            _inList = true;
        }

        private void Rule()
        {
            FlushPending();
            _writer.Rule();
            _list.Reset();
            _inList = false;
        }

        private void ParagraphBlock(Paragraph paragraph)
        {
            var (kind, level, style) = Classify(paragraph);
            if (kind == Kind.Toc)
            {
                return;
            }

            if (paragraph.ParagraphProperties?.PageBreakBefore is { } pageBreak && (pageBreak.Val?.Value ?? true))
            {
                Rule();
            }

            List<TextBoxContent> boxes = [];
            var pieces = new List<Piece>();
            Collect(paragraph, style, pieces, null, boxes);

            // Et sidskift deler afsnittet i to med en streg imellem.
            var segment = new List<Piece>();
            foreach (var piece in pieces)
            {
                if (piece == PageBreakPiece)
                {
                    Segment(paragraph, kind, level, style, segment);
                    Rule();
                    segment = [];
                }
                else
                {
                    segment.Add(piece);
                }
            }

            Segment(paragraph, kind, level, style, segment);
            foreach (var box in boxes)
            {
                Blocks(box.ChildElements);
            }
        }

        private void Segment(Paragraph paragraph, Kind kind, int level, ParagraphStyle style, List<Piece> pieces)
        {
            var text = string.Concat(pieces.Select(x => x.Text)).Replace('\t', ' ');
            var isCode = kind == Kind.Code || (text.Trim().Length > 0 && pieces.Where(x => x.Text.Trim().Length > 0).All(x => x.Code));
            if (isCode)
            {
                if (_quote.Count > 0)
                {
                    FlushPending();
                }

                _code.Add(string.Concat(pieces.Select(x => x.Text)).Replace("\t", "    ").TrimEnd());
                return;
            }

            if (_code.Count > 0)
            {
                FlushPending();
            }

            if (text.Trim().Length == 0)
            {
                return;
            }

            pieces = [.. pieces.Select(x => x with { Text = x.Text.Replace('\t', ' ') })];
            if (kind == Kind.Quote)
            {
                _quote.Add(MarkdownText.Inline(pieces));
                return;
            }

            FlushPending();
            if (kind is Kind.Heading or Kind.Title)
            {
                var plain = pieces.Select(x => x with { Bold = false, Italic = false, Strike = false });
                Emit(MarkdownText.Heading(kind == Kind.Title ? 1 : _hasTitle ? level + 1 : level, MarkdownText.Inline(plain, lineStart: false)));
                return;
            }

            if (ListInfo(paragraph) is { } info && NumberingOf(info.NumId, info.Level) is { IsList: true } numbering)
            {
                var number = numbering.Ordered ? NextNumber(info.NumId, info.Level, numbering.Start) : (int?)null;
                if (!numbering.Ordered)
                {
                    ResetDeeper(info.NumId, info.Level);
                }

                EmitListItem(_list.Item(info.Level, numbering.Ordered, MarkdownText.Inline(pieces), number));
                return;
            }

            Emit(MarkdownText.Inline(pieces));
        }

        private void TableBlock(Table table)
        {
            FlushPending();
            var rows = table.Elements<TableRow>().ToList();
            if (rows.Count == 1 && rows[0].Elements<TableCell>().Count() == 1)
            {
                // En tabel med én celle bruges til layout: indholdet læses som almindelige afsnit.
                Blocks(rows[0].Elements<TableCell>().First().ChildElements);
                return;
            }

            var cells = new List<IReadOnlyList<string>>();
            foreach (var row in rows)
            {
                var line = new List<string>();
                foreach (var cell in row.Elements<TableCell>())
                {
                    line.Add(CellText(cell));
                    for (var extra = 1; extra < (cell.TableCellProperties?.GridSpan?.Val?.Value ?? 1) && extra < 64; extra++)
                    {
                        line.Add(string.Empty);
                    }
                }

                if (line.Any(x => x.Trim().Length > 0))
                {
                    cells.Add(line);
                }
            }

            Emit(MarkdownText.Table(cells));
        }

        private string CellText(TableCell cell)
        {
            var parts = new List<string>();
            foreach (var element in cell.ChildElements)
            {
                switch (element)
                {
                    case Paragraph paragraph:
                        var (kind, _, style) = Classify(paragraph);
                        List<TextBoxContent> boxes = [];
                        var pieces = new List<Piece>();
                        Collect(paragraph, style, pieces, null, boxes);
                        pieces = [.. pieces.Where(x => x != PageBreakPiece).Select(x => x with { Text = x.Text.Replace('\t', ' ') })];
                        var text = MarkdownText.Inline(pieces, lineStart: false);
                        if (text.Length > 0)
                        {
                            parts.Add((ListInfo(paragraph) is not null && kind == Kind.Normal ? "• " : string.Empty) + text);
                        }

                        break;
                    case Table nested:
                        var nestedText = string.Join(" | ", nested.Descendants<TableRow>().SelectMany(row => row.Elements<TableCell>()).Select(CellText).Where(x => x.Length > 0));
                        if (nestedText.Length > 0)
                        {
                            parts.Add(nestedText);
                        }

                        break;
                }
            }

            return string.Join("\n", parts);
        }

        // ----- Afsnit: typografi og tekst -----

        private (Kind Kind, int Level, ParagraphStyle Style) Classify(Paragraph paragraph)
        {
            var styleId = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
            var chain = Chain(styleId);
            var name = chain.FirstOrDefault()?.StyleName?.Val?.Value;
            var names = new[] { name, styleId }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Replace(" ", string.Empty).ToLowerInvariant()).ToList();

            var kind = Kind.Normal;
            var level = 0;
            if (names.Any(x => TocName().IsMatch(x)))
            {
                kind = Kind.Toc;
            }
            else if (names.Any(x => x is "title" or "titel"))
            {
                kind = Kind.Title;
            }
            else if (names.Select(x => HeadingName().Match(x)).FirstOrDefault(x => x.Success) is { } heading)
            {
                kind = Kind.Heading;
                level = int.Parse(heading.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (names.Any(x => QuoteName().IsMatch(x)))
            {
                kind = Kind.Quote;
            }
            else if (names.Any(x => CodeName().IsMatch(x)))
            {
                kind = Kind.Code;
            }

            level = Math.Clamp(level, 0, 6);
            var keep = kind is Kind.Normal or Kind.Code;
            return (kind, level, new ParagraphStyle(
                keep && Toggle(chain, x => x.StyleRunProperties?.Bold) == true,
                keep && Toggle(chain, x => x.StyleRunProperties?.Italic) == true,
                keep && (Toggle(chain, x => x.StyleRunProperties?.Strike) == true || Toggle(chain, x => x.StyleRunProperties?.DoubleStrike) == true),
                IsMonospace(chain.Select(x => x.StyleRunProperties?.RunFonts?.Ascii?.Value).FirstOrDefault(x => x is not null)),
                keep));
        }

        private List<Style> Chain(string? styleId)
        {
            var chain = new List<Style>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (styleId is not null && seen.Add(styleId) && _styles.TryGetValue(styleId, out var style))
            {
                chain.Add(style);
                styleId = style.BasedOn?.Val?.Value;
            }

            return chain;
        }

        private static bool? Toggle(List<Style> chain, Func<Style, OnOffType?> select)
        {
            foreach (var style in chain)
            {
                if (select(style) is { } value)
                {
                    return value.Val?.Value ?? true;
                }
            }

            return null;
        }

        private static bool IsMonospace(string? font) =>
            font is not null && MonospaceFonts.Any(x => font.Contains(x, StringComparison.OrdinalIgnoreCase));

        // ----- Tekst i afsnit -----

        private void Collect(OpenXmlElement container, ParagraphStyle style, List<Piece> pieces, string? url, List<TextBoxContent> boxes)
        {
            foreach (var child in container.ChildElements)
            {
                switch (child)
                {
                    case Run run:
                        RunPieces(run, style, pieces, url, boxes);
                        break;
                    case Hyperlink link:
                        Collect(link, style, pieces, LinkUrl(link) ?? url, boxes);
                        break;
                    case InsertedRun or MoveToRun or SdtRun or SdtContentRun or SimpleField or CustomXmlRun:
                        Collect(child, style, pieces, url, boxes);
                        break;
                }
            }
        }

        private string? LinkUrl(Hyperlink link)
        {
            var id = link.Id?.Value;
            var uri = id is null ? null : _main.HyperlinkRelationships.FirstOrDefault(x => x.Id == id)?.Uri;
            return uri is { IsAbsoluteUri: true } && uri.Scheme is "http" or "https" or "mailto" ? uri.AbsoluteUri.Replace("mailto:", "mailto:") : null;
        }

        private void RunPieces(Run run, ParagraphStyle style, List<Piece> pieces, string? url, List<TextBoxContent> boxes)
        {
            var properties = run.RunProperties;
            var characterChain = Chain(properties?.RunStyle?.Val?.Value);
            var bold = false;
            var italic = false;
            var strike = false;
            if (style.KeepFormatting)
            {
                bold = State(properties?.Bold) ?? Toggle(characterChain, x => x.StyleRunProperties?.Bold) ?? style.Bold;
                italic = State(properties?.Italic) ?? Toggle(characterChain, x => x.StyleRunProperties?.Italic) ?? style.Italic;
                strike = State(properties?.Strike) ?? State(properties?.DoubleStrike) ??
                         Toggle(characterChain, x => x.StyleRunProperties?.Strike) ?? style.Strike;
            }

            var code = IsMonospace(properties?.RunFonts?.Ascii?.Value) ||
                       characterChain.Any(x => IsMonospace(x.StyleRunProperties?.RunFonts?.Ascii?.Value) || CodeCharacterName().IsMatch(x.StyleName?.Val?.Value ?? string.Empty)) ||
                       (properties?.RunFonts is null && style.Code);

            var text = new System.Text.StringBuilder();

            void Flush()
            {
                if (text.Length > 0)
                {
                    pieces.Add(new Piece(text.ToString(), bold, italic, strike, code, url));
                    text.Clear();
                }
            }

            foreach (var child in run.ChildElements)
            {
                switch (child)
                {
                    case Text value:
                        text.Append(value.Text);
                        break;
                    case TabChar:
                        text.Append('\t');
                        break;
                    case Break { Type.Value: var type } when type == BreakValues.Page:
                        Flush();
                        pieces.Add(PageBreakPiece);
                        break;
                    case Break or CarriageReturn:
                        text.Append('\n');
                        break;
                    case NoBreakHyphen:
                        text.Append('-');
                        break;
                    case FootnoteReference or EndnoteReference:
                        _footnotes++;
                        break;
                    case AlternateContent alternate:
                        Objects(alternate.Elements<AlternateContentChoice>().FirstOrDefault() ?? (OpenXmlElement?)alternate.Elements<AlternateContentFallback>().FirstOrDefault(), boxes);
                        break;
                    case Drawing or Picture or EmbeddedObject:
                        Objects(child, boxes);
                        break;
                }
            }

            Flush();
        }

        /// <summary>Tekstboksene i et billede eller en figur kommer med som afsnit efter afsnittet, og billeder tælles.</summary>
        private void Objects(OpenXmlElement? element, List<TextBoxContent> boxes)
        {
            if (element is null)
            {
                return;
            }

            boxes.AddRange(element.Descendants<TextBoxContent>().Where(x => !x.Ancestors<TextBoxContent>().Any()));
            var blips = element.Descendants<DocumentFormat.OpenXml.Drawing.Blip>().Count(x => !x.Ancestors<TextBoxContent>().Any());
            _images += blips > 0 ? blips : element.Descendants<DocumentFormat.OpenXml.Vml.ImageData>().Count(x => !x.Ancestors<TextBoxContent>().Any());
        }

        private static bool? State(OnOffType? value) => value is null ? null : value.Val?.Value ?? true;

        // ----- Lister -----

        private static (int NumId, int Level)? ListInfoOf(Paragraph paragraph, List<Style> chain)
        {
            var direct = paragraph.ParagraphProperties?.NumberingProperties;
            var numId = direct?.NumberingId?.Val?.Value;
            var level = direct?.NumberingLevelReference?.Val?.Value;
            foreach (var style in chain)
            {
                var inherited = style.StyleParagraphProperties?.NumberingProperties;
                numId ??= inherited?.NumberingId?.Val?.Value;
                level ??= inherited?.NumberingLevelReference?.Val?.Value;
            }

            return numId is null or 0 ? null : (numId.Value, Math.Clamp(level ?? 0, 0, 8));
        }

        private (int NumId, int Level)? ListInfo(Paragraph paragraph) =>
            ListInfoOf(paragraph, Chain(paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value));

        /// <summary>Om punktet er et punkt i en liste, om listen er nummereret, og hvilket tal den begynder med. Uden definition er det en punktliste.</summary>
        private (bool IsList, bool Ordered, int Start) NumberingOf(int numId, int level)
        {
            var numbering = _main.NumberingDefinitionsPart?.Numbering;
            var instance = numbering?.Elements<NumberingInstance>().FirstOrDefault(x => x.NumberID?.Value == numId);
            var abstractId = instance?.AbstractNumId?.Val?.Value;
            var definition = abstractId is null ? null : numbering?.Elements<AbstractNum>().FirstOrDefault(x => x.AbstractNumberId?.Value == abstractId);
            var levelDefinition = definition?.Elements<Level>().FirstOrDefault(x => x.LevelIndex?.Value == level);
            var format = levelDefinition?.NumberingFormat?.Val;
            var start = instance?.Elements<LevelOverride>().FirstOrDefault(x => x.LevelIndex?.Value == level)?.StartOverrideNumberingValue?.Val?.Value
                        ?? levelDefinition?.StartNumberingValue?.Val?.Value ?? 1;
            if (format is null)
            {
                return (true, false, 1);
            }

            return format.Value == NumberFormatValues.None
                ? (false, false, 1)
                : (true, format.Value != NumberFormatValues.Bullet, start);
        }

        private int NextNumber(int numId, int level, int start)
        {
            if (!_counters.TryGetValue(numId, out var counters))
            {
                counters = _counters[numId] = new int[9];
            }

            counters[level] = counters[level] == 0 ? start : counters[level] + 1;
            Array.Clear(counters, level + 1, counters.Length - level - 1);
            return counters[level];
        }

        private void ResetDeeper(int numId, int level)
        {
            if (_counters.TryGetValue(numId, out var counters))
            {
                Array.Clear(counters, level, counters.Length - level);
            }
        }
    }

    /// <summary>Et sidskift i listen af stykker. Teksten er et tegn, ingen tekst har.</summary>
    private static readonly Piece PageBreakPiece = new("\f");

    [GeneratedRegex(@"^(?:toc\d*|tocheading|indholdsfortegnelse\d*|overskrifttilindholdsfortegnelse)$")]
    private static partial Regex TocName();

    [GeneratedRegex(@"^(?:heading|overskrift)([1-6])$")]
    private static partial Regex HeadingName();

    [GeneratedRegex(@"^(?:quote|citat|intensequote|intensivtcitat|kraftigtcitat|blocktext|blocktekst)$")]
    private static partial Regex QuoteName();

    [GeneratedRegex(@"^(?:code|kode|codeblock|kodeblok|sourcecode|htmlpreformatted|preformattedtext|macrotext|makrotekst|verbatim)$")]
    private static partial Regex CodeName();

    [GeneratedRegex(@"^(?:code|kode|html code|source code char|verbatim char|code char)$", RegexOptions.IgnoreCase)]
    private static partial Regex CodeCharacterName();
}
