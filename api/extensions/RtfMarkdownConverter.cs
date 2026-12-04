using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Piece = api.Extensions.MarkdownText.Piece;

namespace api.Extensions;

/// <summary>
/// En RTF-fil som Markdown (step 53), læst med en lille RTF-læser uden pakker. Overskrifter (typografierne Overskrift/Heading 1-6, Titel og
/// afsnit med \outlinelevel), fed, kursiv, overstreget, links (HYPERLINK-felter), linjeskift, punkt- og nummererede lister (teksten i \listtext og
/// \pntext), tabeller (\trowd, \cell og \row), citater, kodeblokke (skrifter som Courier) og sidskift. Tegn med \'hh (Windows-1252 eller filens \ansicpg) og
/// \uN bliver rigtige tegn. Sidehoveder, sidefødder, fodnoter, billeder, figurer og skjult tekst kommer ikke med, og billeder, figurer og fodnoter står
/// som advarsler. Ren hjælper.
/// </summary>
public static partial class RtfMarkdownConverter
{
    private const int MaxDepth = 1000;

    private static readonly string[] MonospaceFonts =
        ["courier", "consolas", "monospace", " mono", "lucida console", "monaco", "menlo", "cascadia", "source code", "typewriter", "fixedsys"];

    /// <summary>Destinationer, hvis indhold aldrig er en del af teksten.</summary>
    private static readonly HashSet<string> SkippedDestinations = new(StringComparer.Ordinal)
    {
        "colortbl", "info", "header", "headerl", "headerr", "headerf", "footer", "footerl", "footerr", "footerf", "annotation", "atnauthor", "atnid",
        "atntime", "atnref", "generator", "listtable", "listoverridetable", "revtbl", "rsidtbl", "themedata", "colorschememapping", "datastore",
        "latentstyles", "xmlnstbl", "pgdsctbl", "template", "xe", "tc", "tcn", "txe", "rxe", "private", "nonshppict", "shpinst", "falt", "panose",
        "fontemb", "fontfile", "objdata", "result", "mmathPr", "wgrffmtfilter", "fchars", "lchars", "userprops", "defchp", "defpap", "pnseclvl",
        "pn", "protusertbl", "ftnsep", "ftnsepc", "aftnsep", "aftnsepc", "docvar", "formfield", "filetbl", "bkmkstart", "bkmkend", "pgp", "pgptbl"
    };

    public static MarkdownConversionResult ToMarkdown(Stream stream, int maxChars = int.MaxValue)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        if (buffer.Length > MarkdownText.MaxTextBytes)
        {
            throw new ConversionException($"Filen er for stor til at blive læst (mere end {MarkdownText.MaxTextBytes / (1024 * 1024)} MB).");
        }

        var text = Encoding.Latin1.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        if (!text.AsSpan().TrimStart().StartsWith("{\\rtf", StringComparison.Ordinal))
        {
            throw new ConversionException("Filen er ikke en gyldig RTF-fil. Den begynder ikke med {\\rtf.");
        }

        var document = new Parser(text).Parse();
        return Render(document, maxChars);
    }

    // ----- Læsning -----

    private enum Destination
    {
        None,
        Fonts,
        Styles,
        Instruction,
        ListText
    }

    private enum Kind
    {
        Normal,
        Heading,
        Title,
        Quote,
        Code
    }

    private abstract record Item;

    private sealed record ParagraphItem(Kind Kind, int Level, IReadOnlyList<Piece> Pieces, bool IsList, int ListLevel, bool Ordered, int? Number) : Item;

    private sealed record TableItem(IReadOnlyList<IReadOnlyList<string>> Rows) : Item;

    private sealed record RuleItem : Item;

    private sealed class Document
    {
        public List<Item> Items { get; } = [];

        public int Images { get; set; }

        public int Footnotes { get; set; }

        public int Figures { get; set; }
    }

    private sealed class State
    {
        public bool Bold;
        public bool Italic;
        public bool Strike;
        public bool Hidden;
        public bool Skip;
        public bool AtStart = true;
        public bool Ignorable;
        public int Uc = 1;
        public int Font = -1;
        public string? Url;
        public string? FieldUrl;
        public bool FieldSkip;
        public Destination Destination;

        public State Fork() => (State)MemberwiseClone();
    }

    private sealed class ParagraphProperties
    {
        public int? Style;
        public int? Outline;
        public int? ListId;
        public int ListLevel;
        public bool InTable;
    }

    private sealed class Parser(string source)
    {
        private readonly Document _document = new();
        private readonly Stack<State> _stack = new();
        private readonly Dictionary<int, string> _styleNames = [];
        private readonly Dictionary<int, int> _styleOutlines = [];
        private readonly Dictionary<int, bool> _fontIsMono = [];
        private readonly List<Piece> _pieces = [];
        private readonly StringBuilder _run = new();
        private readonly StringBuilder _marker = new();
        private readonly StringBuilder _instruction = new();
        private readonly StringBuilder _captured = new();
        private readonly List<IReadOnlyList<string>> _tableRows = [];
        private readonly List<string> _rowCells = [];
        private State _state = new();
        private ParagraphProperties _paragraph = new();
        private Encoding _ansi = Encoding.Latin1;
        private bool _ansiLoaded;
        private int _ansiPage = 1252;
        private int _position;
        private int? _capturedNumber;
        private int? _capturedOutline;
        private bool _capturedIsParagraph = true;

        public Document Parse()
        {
            while (_position < source.Length)
            {
                var c = source[_position];
                switch (c)
                {
                    case '{':
                        FlushRun();
                        if (_stack.Count >= MaxDepth)
                        {
                            throw new ConversionException("RTF-filen er bygget forkert: grupperne ligger for dybt.");
                        }

                        _stack.Push(_state);
                        _state = _state.Fork();
                        _state.AtStart = true;
                        _state.Ignorable = false;
                        _position++;
                        break;
                    case '}':
                        FlushRun();
                        Close();
                        _position++;
                        break;
                    case '\\':
                        _position++;
                        Control();
                        break;
                    case '\r' or '\n':
                        _position++;
                        break;
                    default:
                        var start = _position;
                        while (_position < source.Length && source[_position] is not ('{' or '}' or '\\' or '\r' or '\n'))
                        {
                            _position++;
                        }

                        Text(source[start.._position]);
                        break;
                }
            }

            FlushRun();
            EndParagraph(force: true);
            FlushTable();
            return _document;
        }

        private void Close()
        {
            if (_stack.Count == 0)
            {
                return;
            }

            var closing = _state;
            _state = _stack.Pop();
            if (closing.Destination == Destination.Instruction && _state.Destination != Destination.Instruction)
            {
                var instruction = _instruction.ToString().Trim();
                _instruction.Clear();
                var match = HyperlinkField().Match(instruction);
                var url = match.Success ? match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value : null;
                _state.FieldUrl = url is not null && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto" ? url : null;
                _state.FieldSkip = TocField().IsMatch(instruction);
            }
            else if (closing.Destination == Destination.ListText && _state.Destination != Destination.ListText)
            {
                // Punktet i listen er det, der stod i gruppen. Det bliver brugt, når afsnittet er færdigt.
            }
        }

        // ----- Tekst -----

        private void Text(string text)
        {
            switch (_state.Destination)
            {
                case Destination.Fonts or Destination.Styles:
                    foreach (var c in text)
                    {
                        if (c == ';')
                        {
                            Commit();
                        }
                        else
                        {
                            _captured.Append(c);
                        }
                    }

                    return;
                case Destination.Instruction:
                    _instruction.Append(text);
                    return;
                case Destination.ListText:
                    _marker.Append(text);
                    return;
            }

            if (_state.Skip || _state.Hidden || _state.FieldSkip)
            {
                return;
            }

            _state.AtStart = false;
            _run.Append(text);
        }

        private void Append(string text)
        {
            if (_state.Destination is Destination.Fonts or Destination.Styles)
            {
                _captured.Append(text);
                return;
            }

            Text(text);
        }

        private void FlushRun()
        {
            if (_run.Length == 0)
            {
                return;
            }

            var mono = _state.Font >= 0 && _fontIsMono.GetValueOrDefault(_state.Font);
            _pieces.Add(new Piece(_run.ToString(), _state.Bold, _state.Italic, _state.Strike, mono, _state.Url));
            _run.Clear();
        }

        private void Commit()
        {
            var name = _captured.ToString().Trim();
            _captured.Clear();
            var number = _capturedNumber;
            var outline = _capturedOutline;
            var isParagraph = _capturedIsParagraph;
            _capturedNumber = null;
            _capturedOutline = null;
            _capturedIsParagraph = true;
            if (name.Length == 0)
            {
                return;
            }

            if (_state.Destination == Destination.Fonts)
            {
                _fontIsMono[number ?? -1] = MonospaceFonts.Any(x => name.Contains(x, StringComparison.OrdinalIgnoreCase));
            }
            else if (isParagraph)
            {
                _styleNames[number ?? 0] = name;
                if (outline is >= 0 and < 9)
                {
                    _styleOutlines[number ?? 0] = outline.Value;
                }
            }
        }

        // ----- Styreord -----

        private void Control()
        {
            if (_position >= source.Length)
            {
                return;
            }

            var c = source[_position];
            if (!char.IsAsciiLetter(c))
            {
                _position++;
                Symbol(c);
                return;
            }

            var start = _position;
            while (_position < source.Length && char.IsAsciiLetter(source[_position]))
            {
                _position++;
            }

            var word = source[start.._position];
            int? parameter = null;
            var numberStart = _position;
            if (_position < source.Length && source[_position] == '-')
            {
                _position++;
            }

            var digitsStart = _position;
            while (_position < source.Length && char.IsAsciiDigit(source[_position]))
            {
                _position++;
            }

            if (_position > digitsStart && int.TryParse(source.AsSpan(numberStart, _position - numberStart), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
            {
                parameter = value;
            }
            else
            {
                _position = numberStart;
            }

            if (_position < source.Length && source[_position] == ' ')
            {
                _position++;
            }

            Word(word, parameter);
        }

        private void Symbol(char c)
        {
            if (c == '*')
            {
                _state.Ignorable = true;
                return;
            }

            if (_state.Skip || _state.Destination is Destination.Fonts or Destination.Styles)
            {
                if (c == '\'')
                {
                    _position = Math.Min(source.Length, _position + 2);
                }

                return;
            }

            switch (c)
            {
                case '\\' or '{' or '}':
                    Text(c.ToString());
                    break;
                case '\'':
                    Hex();
                    break;
                case '~':
                    Text("\u00a0");
                    break;
                case '_':
                    Text("-");
                    break;
                case '\r' or '\n':
                    if (_state.Destination == Destination.None)
                    {
                        EndParagraph();
                    }

                    break;
            }
        }

        private void Hex()
        {
            if (_position + 2 > source.Length || !byte.TryParse(source.AsSpan(_position, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return;
            }

            _position += 2;
            if (value < 0x80)
            {
                Text(((char)value).ToString());
                return;
            }

            if (!_ansiLoaded)
            {
                _ansiLoaded = true;
                try
                {
                    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                    _ansi = Encoding.GetEncoding(_ansiPage);
                }
                catch (ArgumentException)
                {
                    _ansi = Encoding.Latin1;
                }
            }

            Text(_ansi.GetString([value]));
        }

        private void Word(string word, int? parameter)
        {
            var state = _state;
            if (state.Ignorable)
            {
                state.Ignorable = false;
                if (word == "fldinst")
                {
                    state.Destination = Destination.Instruction;
                    state.AtStart = false;
                    return;
                }

                if (!(word is "listtext" or "pntext"))
                {
                    state.Skip = true;
                    return;
                }
            }

            if (state.AtStart)
            {
                state.AtStart = false;
                if (StartDestination(word))
                {
                    return;
                }
            }

            if (state.Skip)
            {
                if (word == "bin" && parameter is > 0)
                {
                    _position = Math.Min(source.Length, _position + parameter.Value);
                }

                return;
            }

            if (state.Destination is Destination.Fonts or Destination.Styles)
            {
                switch (word)
                {
                    case "f" when state.Destination == Destination.Fonts:
                    case "s" when state.Destination == Destination.Styles:
                        _capturedNumber = parameter;
                        break;
                    case "cs" or "ts":
                        _capturedIsParagraph = false;
                        break;
                    case "outlinelevel":
                        _capturedOutline = parameter;
                        break;
                }

                return;
            }

            // Det, der står i en punktmarkering eller et felts instruktion, er kun tekst: styreord om afsnit hører ikke til dem.
            var textOnly = state.Destination is Destination.Instruction or Destination.ListText;
            switch (word)
            {
                case "tab":
                    Append("\t");
                    return;
                case "emdash":
                    Append("\u2014");
                    return;
                case "endash":
                    Append("\u2013");
                    return;
                case "emspace" or "enspace" or "qmspace":
                    Append(" ");
                    return;
                case "bullet":
                    Append("\u2022");
                    return;
                case "lquote":
                    Append("\u2018");
                    return;
                case "rquote":
                    Append("\u2019");
                    return;
                case "ldblquote":
                    Append("\u201c");
                    return;
                case "rdblquote":
                    Append("\u201d");
                    return;
                case "u":
                    Unicode(parameter);
                    return;
                case "uc":
                    state.Uc = Math.Max(0, parameter ?? 1);
                    return;
                case "bin":
                    _position = Math.Min(source.Length, _position + Math.Max(0, parameter ?? 0));
                    return;
            }

            if (textOnly)
            {
                return;
            }

            switch (word)
            {
                case "ansicpg":
                    if (parameter is > 0)
                    {
                        _ansiPage = parameter.Value;
                        _ansiLoaded = false;
                    }

                    break;
                case "par" or "sect":
                    EndParagraph();
                    break;
                case "line":
                    Text("\n");
                    break;
                case "page":
                    FlushRun();
                    EndParagraph();
                    FlushTable();
                    _document.Items.Add(new RuleItem());
                    break;
                case "pard":
                    _paragraph = new ParagraphProperties();
                    break;
                case "plain":
                    FlushRun();
                    state.Bold = false;
                    state.Italic = false;
                    state.Strike = false;
                    break;
                case "b":
                    FlushRun();
                    state.Bold = parameter != 0;
                    break;
                case "i":
                    FlushRun();
                    state.Italic = parameter != 0;
                    break;
                case "strike" or "striked":
                    FlushRun();
                    state.Strike = parameter != 0;
                    break;
                case "v":
                    FlushRun();
                    state.Hidden = parameter != 0;
                    break;
                case "f":
                    FlushRun();
                    state.Font = parameter ?? -1;
                    break;
                case "s":
                    _paragraph.Style = parameter;
                    break;
                case "outlinelevel":
                    _paragraph.Outline = parameter;
                    break;
                case "ls":
                    _paragraph.ListId = parameter;
                    break;
                case "ilvl":
                    _paragraph.ListLevel = Math.Clamp(parameter ?? 0, 0, 8);
                    break;
                case "intbl":
                    _paragraph.InTable = true;
                    break;
                case "cell" or "nestcell":
                    EndCell();
                    break;
                case "row" or "nestrow":
                    EndRow();
                    break;
            }
        }

        /// <summary>Det første styreord i en gruppe kan gøre den til en destination. Giver true, når ordet er brugt.</summary>
        private bool StartDestination(string word)
        {
            var state = _state;
            switch (word)
            {
                case "fonttbl":
                    state.Destination = Destination.Fonts;
                    return true;
                case "stylesheet":
                    state.Destination = Destination.Styles;
                    return true;
                case "listtext" or "pntext":
                    state.Destination = Destination.ListText;
                    _marker.Clear();
                    return true;
                case "fldrslt":
                    state.Url = state.FieldUrl;
                    state.AtStart = false;
                    return true;
                case "pict":
                    state.Skip = true;
                    _document.Images++;
                    return true;
                case "footnote":
                    state.Skip = true;
                    _document.Footnotes++;
                    return true;
                case "shp" or "object" or "do":
                    state.Skip = true;
                    _document.Figures++;
                    return true;
            }

            if (SkippedDestinations.Contains(word))
            {
                state.Skip = true;
                return true;
            }

            return false;
        }

        private void Unicode(int? parameter)
        {
            if (parameter is null)
            {
                return;
            }

            var code = parameter.Value < 0 ? parameter.Value + 65536 : parameter.Value;
            if (code is >= 0 and <= 0xFFFF)
            {
                Text(((char)code).ToString());
            }

            // Efter \uN kommer et eller flere tegn (\ucN), som kun er til læsere, der ikke kender Unicode.
            for (var skipped = 0; skipped < _state.Uc && _position < source.Length; skipped++)
            {
                if (source[_position] == '\\' && _position + 1 < source.Length && source[_position + 1] == '\'')
                {
                    _position = Math.Min(source.Length, _position + 4);
                }
                else if (source[_position] is '\\' or '{' or '}')
                {
                    break;
                }
                else
                {
                    _position++;
                }
            }
        }

        // ----- Afsnit og tabeller -----

        private void EndParagraph(bool force = false)
        {
            FlushRun();
            if (_state.Skip || _state.Destination != Destination.None)
            {
                return;
            }

            if (_paragraph.InTable && !force)
            {
                _pieces.Add(new Piece("\n"));
                return;
            }

            FlushTable();
            var pieces = _pieces.ToList();
            _pieces.Clear();
            var marker = _marker.ToString().Trim();
            _marker.Clear();
            if (!pieces.Any(x => x.Text.Trim().Length > 0))
            {
                return;
            }

            _document.Items.Add(Describe(pieces, marker));
        }

        private ParagraphItem Describe(List<Piece> pieces, string marker)
        {
            var style = _paragraph.Style ?? 0;
            var name = _styleNames.GetValueOrDefault(style)?.Replace(" ", string.Empty).ToLowerInvariant() ?? string.Empty;
            var outline = _paragraph.Outline ?? _styleOutlines.GetValueOrDefault(style, -1);
            var kind = Kind.Normal;
            var level = 0;
            if (name is "title" or "titel")
            {
                kind = Kind.Title;
            }
            else if (HeadingName().Match(name) is { Success: true } heading)
            {
                kind = Kind.Heading;
                level = int.Parse(heading.Groups[1].Value, CultureInfo.InvariantCulture);
            }
            else if (outline is >= 0 and < 6)
            {
                kind = Kind.Heading;
                level = outline + 1;
            }
            else if (QuoteName().IsMatch(name))
            {
                kind = Kind.Quote;
            }
            else if (CodeName().IsMatch(name))
            {
                kind = Kind.Code;
            }

            var isList = kind == Kind.Normal && (marker.Length > 0 || _paragraph.ListId is > 0);
            var number = OrderedMarker().Match(marker) is { Success: true } ordered && ordered.Groups[1].Success ? ParseNumber(ordered.Groups[1].Value) : null;
            if (kind is Kind.Heading or Kind.Title)
            {
                pieces = [.. pieces.Select(x => x with { Bold = false, Italic = false, Strike = false })];
            }

            return new ParagraphItem(kind, level, pieces, isList, _paragraph.ListLevel, OrderedMarker().IsMatch(marker), number);
        }

        private static int? ParseNumber(string value) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

        private void EndCell()
        {
            FlushRun();
            var text = MarkdownText.Inline(_pieces, lineStart: false);
            _pieces.Clear();
            _rowCells.Add(text);
        }

        private void EndRow()
        {
            FlushRun();
            if (_pieces.Any(x => x.Text.Trim().Length > 0))
            {
                EndCell();
            }

            _pieces.Clear();
            if (_rowCells.Any(x => x.Length > 0))
            {
                _tableRows.Add([.. _rowCells]);
            }

            _rowCells.Clear();
        }

        private void FlushTable()
        {
            if (_rowCells.Count > 0)
            {
                EndRow();
            }

            if (_tableRows.Count > 0)
            {
                _document.Items.Add(new TableItem([.. _tableRows]));
                _tableRows.Clear();
            }
        }
    }

    // ----- Skrivning -----

    private static MarkdownConversionResult Render(Document document, int maxChars)
    {
        var writer = new MarkdownText.Writer(maxChars);
        var list = new MarkdownText.ListState();
        var quote = new List<string>();
        var code = new List<string>();
        var inList = false;
        var hasTitle = document.Items.OfType<ParagraphItem>().Any(x => x.Kind == Kind.Title);

        void Flush()
        {
            if (quote.Count > 0)
            {
                writer.Block(MarkdownText.Quote(string.Join("\n\n", quote)));
                quote.Clear();
                list.Reset();
                inList = false;
            }

            if (code.Count > 0)
            {
                writer.Block(MarkdownText.Fence(string.Join('\n', code)));
                code.Clear();
                list.Reset();
                inList = false;
            }
        }

        void Emit(string block)
        {
            Flush();
            writer.Block(block);
            list.Reset();
            inList = false;
        }

        foreach (var item in document.Items)
        {
            if (writer.IsFull)
            {
                break;
            }

            switch (item)
            {
                case RuleItem:
                    Flush();
                    writer.Rule();
                    list.Reset();
                    inList = false;
                    break;
                case TableItem table:
                    Emit(MarkdownText.Table(table.Rows));
                    break;
                case ParagraphItem paragraph:
                    var pieces = paragraph.Pieces.Select(x => x with { Text = x.Text.Replace('\t', ' ') }).ToList();
                    var isCode = paragraph.Kind == Kind.Code || pieces.Where(x => x.Text.Trim().Length > 0).All(x => x.Code);
                    if (isCode)
                    {
                        if (quote.Count > 0)
                        {
                            Flush();
                        }

                        code.Add(string.Concat(paragraph.Pieces.Select(x => x.Text)).Replace("\t", "    ").TrimEnd());
                        break;
                    }

                    if (code.Count > 0)
                    {
                        Flush();
                    }

                    if (paragraph.Kind == Kind.Quote)
                    {
                        quote.Add(MarkdownText.Inline(pieces));
                        break;
                    }

                    Flush();
                    if (paragraph.Kind is Kind.Heading or Kind.Title)
                    {
                        Emit(MarkdownText.Heading(paragraph.Kind == Kind.Title ? 1 : hasTitle ? paragraph.Level + 1 : paragraph.Level, MarkdownText.Inline(pieces, lineStart: false)));
                    }
                    else if (paragraph.IsList)
                    {
                        var entry = list.Item(paragraph.ListLevel, paragraph.Ordered, MarkdownText.Inline(pieces), paragraph.Number);
                        if (inList)
                        {
                            writer.Line(entry);
                        }
                        else
                        {
                            writer.Block(entry);
                        }

                        inList = true;
                    }
                    else
                    {
                        Emit(MarkdownText.Inline(pieces));
                    }

                    break;
            }
        }

        Flush();

        List<string> warnings = [];
        if (document.Images > 0)
        {
            warnings.Add($"{MarkdownText.Count(document.Images, "billede", "billeder")} blev ikke med.");
        }

        if (document.Figures > 0)
        {
            warnings.Add($"{MarkdownText.Count(document.Figures, "figur eller indlejret objekt", "figurer eller indlejrede objekter")} blev ikke med.");
        }

        if (document.Footnotes > 0)
        {
            warnings.Add($"{MarkdownText.Count(document.Footnotes, "fodnote", "fodnoter")} blev ikke med.");
        }

        return writer.Finish(warnings);
    }

    [GeneratedRegex(@"^(?:heading|overskrift)([1-6])$")]
    private static partial Regex HeadingName();

    [GeneratedRegex(@"^(?:quote|citat|intensequote|intensivtcitat|kraftigtcitat|blocktext|blocktekst)$")]
    private static partial Regex QuoteName();

    [GeneratedRegex(@"^(?:code|kode|codeblock|kodeblok|sourcecode|htmlpreformatted|preformattedtext|macrotext|makrotekst|verbatim)$")]
    private static partial Regex CodeName();

    [GeneratedRegex(@"^(?:(\d{1,9})|[A-Za-z]{1,4})[.)]")]
    private static partial Regex OrderedMarker();

    [GeneratedRegex(@"^\s*HYPERLINK\s+(?:""([^""]+)""|(\S+))", RegexOptions.IgnoreCase)]
    private static partial Regex HyperlinkField();

    [GeneratedRegex(@"^\s*(?:TOC|PAGEREF|PAGE|NUMPAGES|SECTIONPAGES)\b", RegexOptions.IgnoreCase)]
    private static partial Regex TocField();
}
