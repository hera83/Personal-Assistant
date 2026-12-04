using System.Collections.Frozen;
using System.Text;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.TrueType;
using UglyToad.PdfPig.Fonts.TrueType.Parser;
using UglyToad.PdfPig.Writer;

namespace api.Extensions;

/// <summary>
/// Markdown som en PDF (step 55) på A4 med PdfPig's <see cref="PdfDocumentBuilder"/>. Overskrifter i tre størrelser, afsnit med ombrydning, fed,
/// kursiv, kode og links (http, https og mailto som rigtige links), punkt- og nummererede lister i flere niveauer med afkrydsning, tabeller med
/// kolonnebredder efter indholdet og ombrydning i cellerne (overskriftsrækken gentages efter et sideskift, og sider skiftes mellem rækkerne), kodeblokke
/// i en skrift med fast bredde, citater og vandrette linjer. Sidefoden har dokumentets titel og "Side X af Y". Skrifterne er Liberation Sans og
/// Liberation Mono (SIL Open Font License 1.1), som ligger i assembly'en (fonts/ i api), så alle tegn i dansk, svensk, norsk, tysk og fransk tekst kommer
/// rigtigt ud uden skrifter på maskinen. Tegn, skriften ikke har, bliver "?". Hjælperen læser kun skrifterne i sin egen assembly (én gang).
/// </summary>
public static class MarkdownPdfWriter
{
    public const string ContentType = "application/pdf";

    private const double PageWidth = 595.28;
    private const double PageHeight = 841.89;
    private const double Margin = 56.7;
    private const double Left = Margin;
    private const double Right = PageWidth - Margin;
    private const double Top = PageHeight - Margin;
    private const double Bottom = Margin + 8;
    private const double FooterBaseline = 34;
    private const double FooterSize = 8;

    private const double BodySize = 10.5;
    private const double BodyLineHeight = BodySize * 1.35;
    private const double CodeSize = 9;
    private const double CodeLineHeight = 12;
    private const double CodePadding = 4;
    private const double TableSize = 9.5;
    private const double TableLineHeight = TableSize * 1.3;
    private const double TablePadding = 4;
    private const double ListIndent = 18;
    private const double QuoteIndent = 14;
    private const double InlineCodeScale = 0.9;

    /// <summary>PdfPig kan højst lægge 255 forskellige tegn i en skrift. Derefter bruges en ny kopi af skriften.</summary>
    private const int MaxCharsPerFont = 250;

    private static readonly Rgb Black = new(0, 0, 0);
    private static readonly Rgb HeadingColor = new(0x1F, 0x38, 0x64);
    private static readonly Rgb LinkColor = new(0x05, 0x63, 0xC1);
    private static readonly Rgb QuoteColor = new(0x40, 0x40, 0x40);
    private static readonly Rgb FooterColor = new(0x80, 0x80, 0x80);
    private static readonly Rgb LineColor = new(0xA0, 0xA0, 0xA0);
    private static readonly Rgb CodeBackground = new(0xF2, 0xF2, 0xF2);
    private static readonly Rgb HeaderBackground = new(0xED, 0xED, 0xED);

    private static readonly Lazy<FontFace[]> Faces = new(() =>
    [
        FontFace.Load("LiberationSans-Regular.ttf"),
        FontFace.Load("LiberationSans-Bold.ttf"),
        FontFace.Load("LiberationSans-Italic.ttf"),
        FontFace.Load("LiberationSans-BoldItalic.ttf"),
        FontFace.Load("LiberationMono-Regular.ttf")
    ]);

    /// <summary>PDF'en som bytes. title står i sidefoden og i dokumentets egenskaber (fx filnavnet uden endelse).</summary>
    public static byte[] Write(string markdown, string? title = null)
    {
        try
        {
            // Tegn skrevet som bogstav og accent hver for sig (fx a og ˚) bliver ét tegn (å), som skriften har.
            markdown = markdown.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            // Teksten har surrogater uden par. Den skrives, som den er, og tegnene bliver "?".
        }

        var writer = new Writer(Faces.Value);
        MarkdownBlock? previous = null;
        foreach (var block in MarkdownReader.Read(markdown))
        {
            if (previous?.Kind == MarkdownBlockKind.ListItem && block.Kind != MarkdownBlockKind.ListItem)
            {
                writer.Space(4);
            }

            switch (block.Kind)
            {
                case MarkdownBlockKind.Heading:
                    writer.Heading(block);
                    break;
                case MarkdownBlockKind.Paragraph:
                    writer.Paragraph(block);
                    break;
                case MarkdownBlockKind.ListItem:
                    writer.ListItem(block);
                    break;
                case MarkdownBlockKind.Quote:
                    writer.Quote(block);
                    break;
                case MarkdownBlockKind.CodeBlock:
                    writer.CodeBlock(block);
                    break;
                case MarkdownBlockKind.Rule:
                    writer.Rule();
                    break;
                case MarkdownBlockKind.Table:
                    writer.Table(block);
                    break;
            }

            previous = block;
        }

        return writer.Build(string.IsNullOrWhiteSpace(title) ? null : title.Trim());
    }

    private enum Face
    {
        Regular,
        Bold,
        Italic,
        BoldItalic,
        Mono
    }

    private readonly record struct Rgb(byte R, byte G, byte B);

    /// <summary>Tekst med samme skrift, størrelse, farve og link.</summary>
    private sealed record Segment(string Text, Face Face, double Size, Rgb Color, string? Url);

    /// <summary>Et stykke af en linje, der tegnes med ét kald.</summary>
    private sealed class Part(Face face, double size, Rgb color, string? url, double x)
    {
        public Face Face { get; } = face;
        public double Size { get; } = size;
        public Rgb Color { get; } = color;
        public string? Url { get; } = url;
        public double X { get; } = x;
        public StringBuilder Text { get; } = new();
        public double Width { get; set; }

        public bool SameStyle(Segment segment) =>
            segment.Face == Face && segment.Size.Equals(Size) && segment.Color == Color && segment.Url == Url;
    }

    private sealed class Line
    {
        public List<Part> Parts { get; } = [];
        public double Width { get; set; }
    }

    /// <summary>Et ord: tekst uden mellemrum, måske i flere stykker med hver sin formatering (fx **fed**,).</summary>
    private sealed class Word
    {
        public List<Segment> Segments { get; } = [];
        public bool SpaceBefore { get; init; }
        public int BreaksBefore { get; init; }
    }

    /// <summary>En skrift: filen og bredden af hvert tegn, den har (i em).</summary>
    private sealed class FontFace(byte[] bytes, FrozenDictionary<char, double> widths)
    {
        public byte[] Bytes { get; } = bytes;
        public FrozenDictionary<char, double> Widths { get; } = widths;

        public bool Has(char c) => Widths.ContainsKey(c);

        public double Width(char c) => Widths.TryGetValue(c, out var width) ? width : Widths.GetValueOrDefault('?');

        public static FontFace Load(string file)
        {
            var name = "Fonts." + file;
            using var stream = typeof(MarkdownPdfWriter).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"Skriften {name} mangler i assembly'en (fonts/ i api).");
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();

            var font = TrueTypeFontParser.Parse(new TrueTypeDataBytes(bytes));
            var cmap = font.WindowsUnicodeCMap ?? throw new InvalidOperationException($"Skriften {name} har ingen Unicode-tabel.");
            double unitsPerEm = font.GetUnitsPerEm();
            var widths = new Dictionary<char, double>();
            for (var code = 0x20; code <= 0xFFFF; code++)
            {
                var c = (char)code;
                if (!char.IsSurrogate(c) && cmap.CharacterCodeToGlyphIndex(code) != 0 && font.TryGetAdvanceWidth(code, out var width))
                {
                    widths[c] = width / unitsPerEm;
                }
            }

            return new FontFace(bytes, widths.ToFrozenDictionary());
        }
    }

    /// <summary>Lægger blokkene ud på siderne fra toppen og ned og skifter side, når der ikke er plads.</summary>
    private sealed class Writer(FontFace[] faces)
    {
        private readonly PdfDocumentBuilder _builder = new();
        private readonly List<PdfPageBuilder> _pages = [];
        private readonly (PdfDocumentBuilder.AddedFont Font, HashSet<char> Chars)?[] _fonts = new (PdfDocumentBuilder.AddedFont, HashSet<char>)?[5];
        private PdfPageBuilder? _page;
        private double _y;
        private Rgb? _fill;
        private Rgb? _stroke;

        private PdfPageBuilder Page
        {
            get
            {
                if (_page is null)
                {
                    NewPage();
                }

                return _page!;
            }
        }

        public void Space(double height)
        {
            if (_page is not null && _y < Top)
            {
                _y = Math.Max(Bottom, _y - height);
            }
        }

        public void Heading(MarkdownBlock block)
        {
            var size = block.Level switch { 1 => 18, 2 => 14.5, 3 => 12, _ => 11 };
            var lineHeight = size * 1.25;
            var lines = Wrap(Segments(MarkdownReader.Inline(block.Text), size, bold: true, italic: block.Level >= 4, HeadingColor), Right - Left);

            // Overskriften står ikke alene nederst på en side: der skal være plads til den og to linjer mere.
            var before = block.Level <= 2 ? 14 : 10;
            if (_page is not null && _y < Top && _y - before - lines.Count * lineHeight - 2 * BodyLineHeight < Bottom)
            {
                NewPage();
            }

            Space(before);
            foreach (var line in lines)
            {
                DrawLine(line, Left, lineHeight, size);
            }

            Space(4);
        }

        public void Paragraph(MarkdownBlock block)
        {
            var segments = new List<Segment>();
            for (var i = 0; i < block.Lines.Count; i++)
            {
                segments.AddRange(Segments(MarkdownReader.Inline(block.Lines[i].Text), BodySize, bold: false, italic: false, Black));
                if (i < block.Lines.Count - 1)
                {
                    segments.Add(new Segment(block.Lines[i].HardBreak ? "\n" : " ", Face.Regular, BodySize, Black, null));
                }
            }

            foreach (var line in Wrap(segments, Right - Left))
            {
                DrawLine(line, Left, BodyLineHeight, BodySize);
            }

            Space(6);
        }

        public void ListItem(MarkdownBlock block)
        {
            var textX = Left + (block.Level + 1) * ListIndent;
            var lines = Wrap(Segments(MarkdownReader.Inline(block.Text.Trim()), BodySize, bold: false, italic: false, Black), Right - textX);
            for (var i = 0; i < lines.Count; i++)
            {
                var baseline = DrawLine(lines[i], textX, BodyLineHeight, BodySize);
                if (i > 0)
                {
                    continue;
                }

                if (block.Checked is { } isChecked)
                {
                    // Afkrydsningsfeltet tegnes, for skriften har ikke ☐ og ☒.
                    const double box = 7.5;
                    var x = textX - 5 - box;
                    Stroke(Black);
                    Page.DrawRectangle(new PdfPoint(x, baseline - 0.5), box, box, 0.6);
                    if (isChecked)
                    {
                        Page.DrawLine(new PdfPoint(x + 1.5, baseline + 1), new PdfPoint(x + box - 1.5, baseline + box - 2), 0.8);
                        Page.DrawLine(new PdfPoint(x + 1.5, baseline + box - 2), new PdfPoint(x + box - 1.5, baseline + 1), 0.8);
                    }
                }
                else
                {
                    var marker = Clean(MarkdownReader.Marker(block), Face.Regular);
                    DrawText(marker, Face.Regular, BodySize, textX - 5 - TextWidth(marker, Face.Regular, BodySize), baseline, Black);
                }
            }

            Space(2.5);
        }

        public void Quote(MarkdownBlock block)
        {
            var textX = Left + QuoteIndent;
            foreach (var line in Wrap(Segments(MarkdownReader.Inline(block.Text), BodySize, bold: false, italic: true, QuoteColor), Right - textX))
            {
                EnsureRoom(BodyLineHeight);
                Rectangle(Left + 2, _y - BodyLineHeight, 2.5, BodyLineHeight, LineColor);
                DrawLine(line, textX, BodyLineHeight, BodySize);
            }

            Space(6);
        }

        public void CodeBlock(MarkdownBlock block)
        {
            var width = Right - Left - 2 * CodePadding;
            List<string> lines = block.CodeLines.Count == 0 ? [string.Empty] : block.CodeLines;
            Space(2);
            EnsureRoom(CodePadding + CodeLineHeight);
            Rectangle(Left, _y - CodePadding, Right - Left, CodePadding, CodeBackground);
            _y -= CodePadding;
            foreach (var line in lines)
            {
                foreach (var chunk in SplitToWidth(Clean(line, Face.Mono), Face.Mono, CodeSize, width))
                {
                    EnsureRoom(CodeLineHeight);
                    Rectangle(Left, _y - CodeLineHeight, Right - Left, CodeLineHeight, CodeBackground);
                    DrawText(chunk, Face.Mono, CodeSize, Left + CodePadding, _y - CodeLineHeight + CodeSize * 0.3, Black);
                    _y -= CodeLineHeight;
                }
            }

            if (_y - CodePadding >= Bottom)
            {
                Rectangle(Left, _y - CodePadding, Right - Left, CodePadding, CodeBackground);
                _y -= CodePadding;
            }

            Space(8);
        }

        public void Rule()
        {
            Space(4);
            EnsureRoom(8);
            Stroke(LineColor);
            Page.DrawLine(new PdfPoint(Left, _y - 4), new PdfPoint(Right, _y - 4), 0.75);
            _y -= 8;
            Space(4);
        }

        public void Table(MarkdownBlock table)
        {
            var columns = Math.Max(1, table.Header.Count);
            List<Segment> Cell(List<string> row, int column, bool bold) => column < row.Count
                ? Segments(MarkdownReader.Inline(row[column]), TableSize, bold, italic: false, Black)
                : [];

            var header = Enumerable.Range(0, columns).Select(c => Cell(table.Header, c, bold: true)).ToList();
            var rows = table.Rows.Select(row => Enumerable.Range(0, columns).Select(c => Cell(row, c, bold: false)).ToList()).ToList();
            var widths = ColumnWidths(rows.Prepend(header).ToList(), columns);

            var headerLines = WrapRow(header, widths);
            var headerHeight = RowHeight(headerLines);
            var repeatHeader = headerHeight < (Top - Bottom) / 3;

            Space(2);
            var first = rows.Count > 0 ? RowHeight(WrapRow(rows[0], widths)) : 0;
            if (_page is not null && _y < Top && _y - headerHeight - first < Bottom && headerHeight + first <= Top - Bottom)
            {
                NewPage();
            }

            DrawRow(headerLines, widths, isHeader: true, null);
            foreach (var row in rows)
            {
                DrawRow(WrapRow(row, widths), widths, isHeader: false, repeatHeader ? headerLines : null);
            }

            Space(8);
        }

        /// <summary>Kolonnernes bredde: så bred som indholdet, hvis der er plads, ellers mindst det længste ord og resten fordelt efter indholdet.</summary>
        private double[] ColumnWidths(List<List<List<Segment>>> rows, int columns)
        {
            var available = Right - Left;
            var natural = new double[columns];
            var minimum = new double[columns];
            foreach (var row in rows)
            {
                for (var c = 0; c < columns; c++)
                {
                    var words = Words(row[c]);
                    var total = 0.0;
                    foreach (var word in words)
                    {
                        var width = WordWidth(word);
                        total += width + (word.SpaceBefore ? SpaceWidth(word.Segments[0]) : 0);
                        minimum[c] = Math.Max(minimum[c], width + 2 * TablePadding);
                    }

                    natural[c] = Math.Max(natural[c], total + 2 * TablePadding);
                }
            }

            for (var c = 0; c < columns; c++)
            {
                natural[c] = Math.Max(natural[c], 2 * TablePadding + TableSize);
                minimum[c] = Math.Max(minimum[c], 2 * TablePadding + TableSize);
            }

            var naturalSum = natural.Sum();
            if (naturalSum <= available)
            {
                return [.. natural.Select(x => x * available / naturalSum)];
            }

            var minimumSum = minimum.Sum();
            if (minimumSum >= available)
            {
                return [.. minimum.Select(x => x * available / minimumSum)];
            }

            // Smalle kolonner får hele deres bredde, hvis de kan nøjes med deres andel af resten. De brede deler det, der er tilbage, efter indholdet.
            var widths = (double[])minimum.Clone();
            var remaining = available - minimumSum;
            var open = Enumerable.Range(0, columns).Where(c => natural[c] > minimum[c]).ToList();
            while (open.Count > 0)
            {
                var share = remaining / open.Count;
                var satisfied = open.Where(c => natural[c] - minimum[c] <= share).ToList();
                if (satisfied.Count == 0)
                {
                    var wanted = open.Sum(c => natural[c] - minimum[c]);
                    foreach (var c in open)
                    {
                        widths[c] += remaining * (natural[c] - minimum[c]) / wanted;
                    }

                    break;
                }

                foreach (var c in satisfied)
                {
                    widths[c] = natural[c];
                    remaining -= natural[c] - minimum[c];
                    open.Remove(c);
                }
            }

            return widths;
        }

        private List<List<Line>> WrapRow(List<List<Segment>> cells, double[] widths) =>
            [.. cells.Select((cell, c) => Wrap(cell, widths[c] - 2 * TablePadding))];

        private static double RowHeight(List<List<Line>> cells) => Math.Max(1, cells.Max(x => x.Count)) * TableLineHeight + 2 * TablePadding;

        /// <summary>
        /// Tegner en række. Er der ikke plads, kommer rækken på næste side (med overskriftsrækken først). Er rækken højere end en hel side, deles
        /// den mellem linjerne.
        /// </summary>
        private void DrawRow(List<List<Line>> cells, double[] widths, bool isHeader, List<List<Line>>? header)
        {
            var total = Math.Max(1, cells.Max(x => x.Count));
            var start = 0;
            while (start < total)
            {
                var room = (int)Math.Floor((_y - Bottom - 2 * TablePadding) / TableLineHeight);
                var wholeRowFitsOnNewPage = (total - start) * TableLineHeight + 2 * TablePadding + (header is null ? 0 : RowHeight(header)) <= Top - Bottom;
                if (room < 1 || (room < total - start && wholeRowFitsOnNewPage && _y < Top))
                {
                    NewPage();
                    if (header is not null)
                    {
                        DrawRow(header, widths, isHeader: true, null);
                    }

                    continue;
                }

                var count = Math.Min(total - start, Math.Max(1, room));
                var height = count * TableLineHeight + 2 * TablePadding;
                var x = Left;
                if (isHeader)
                {
                    foreach (var width in widths)
                    {
                        Rectangle(x, _y - height, width, height, HeaderBackground);
                        x += width;
                    }
                }

                x = Left;
                Stroke(LineColor);
                foreach (var width in widths)
                {
                    Page.DrawRectangle(new PdfPoint(x, _y - height), width, height, 0.5);
                    x += width;
                }

                x = Left;
                for (var c = 0; c < cells.Count; c++)
                {
                    for (var i = start; i < Math.Min(start + count, cells[c].Count); i++)
                    {
                        var baseline = _y - TablePadding - (i - start + 1) * TableLineHeight + TableSize * 0.3;
                        DrawParts(cells[c][i], x + TablePadding, baseline);
                    }

                    x += widths[c];
                }

                _y -= height;
                start += count;
                if (start < total)
                {
                    NewPage();
                    if (header is not null)
                    {
                        DrawRow(header, widths, isHeader: true, null);
                    }
                }
            }
        }

        /// <summary>Sidefoden på alle sider og dokumentets egenskaber. Til sidst selve PDF'en.</summary>
        public byte[] Build(string? title)
        {
            _ = Page;
            var cleanTitle = title is null ? null : Clean(title.ReplaceLineEndings(" "), Face.Regular);
            for (var i = 0; i < _pages.Count; i++)
            {
                // Farverne er ukendte sidst på en side, der allerede er tegnet. De sættes igen.
                _page = _pages[i];
                _fill = null;
                _stroke = null;
                var number = Clean($"Side {i + 1} af {_pages.Count}", Face.Regular);
                var numberWidth = TextWidth(number, Face.Regular, FooterSize);
                DrawText(number, Face.Regular, FooterSize, Right - numberWidth, FooterBaseline, FooterColor);
                if (cleanTitle is { Length: > 0 })
                {
                    DrawText(FitWidth(cleanTitle, Face.Regular, FooterSize, Right - Left - numberWidth - 24), Face.Regular, FooterSize, Left, FooterBaseline,
                        FooterColor);
                }
            }

            if (title is not null)
            {
                _builder.DocumentInformation.Title = title;
            }

            return _builder.Build();
        }

        // ----- Sider, farver og tegning -----

        private void NewPage()
        {
            _page = _builder.AddPage(PageWidth, PageHeight);
            _pages.Add(_page);
            _y = Top;
            _fill = Black;
            _stroke = Black;
        }

        private void EnsureRoom(double height)
        {
            if (_page is null || (_y - height < Bottom && _y < Top))
            {
                NewPage();
            }
        }

        private void Fill(Rgb color)
        {
            if (_fill != color)
            {
                Page.SetTextAndFillColor(color.R, color.G, color.B);
                _fill = color;
            }
        }

        private void Stroke(Rgb color)
        {
            if (_stroke != color)
            {
                Page.SetStrokeColor(color.R, color.G, color.B);
                _stroke = color;
            }
        }

        private void Rectangle(double x, double y, double width, double height, Rgb color)
        {
            Fill(color);
            Stroke(color);
            Page.DrawRectangle(new PdfPoint(x, y), width, height, 0.1, fill: true);
        }

        /// <summary>Tegner en linje under de foregående og returnerer grundlinjen.</summary>
        private double DrawLine(Line line, double x, double lineHeight, double size)
        {
            EnsureRoom(lineHeight);
            var baseline = _y - lineHeight + size * 0.3;
            DrawParts(line, x, baseline);
            _y -= lineHeight;
            return baseline;
        }

        private void DrawParts(Line line, double x, double baseline)
        {
            foreach (var part in line.Parts)
            {
                var text = part.Text.ToString();
                DrawText(text, part.Face, part.Size, x + part.X, baseline, part.Color);
                if (part.Url is not null && text.Trim().Length > 0)
                {
                    Stroke(part.Color);
                    Page.DrawLine(new PdfPoint(x + part.X, baseline - 1.5), new PdfPoint(x + part.X + part.Width, baseline - 1.5), 0.5);
                    Page.AddLink(part.Url, new PdfRectangle(x + part.X, baseline - part.Size * 0.25, x + part.X + part.Width, baseline + part.Size * 0.9));
                }
            }
        }

        /// <summary>Tegner teksten. Skriften skiftes til en ny kopi, når den har fået så mange forskellige tegn, som PdfPig kan rumme.</summary>
        private void DrawText(string text, Face face, double size, double x, double baseline, Rgb color)
        {
            if (text.Length == 0)
            {
                return;
            }

            Fill(color);
            var chunk = new StringBuilder();
            var chunkX = x;
            var slot = _fonts[(int)face];
            foreach (var c in text)
            {
                if (slot is null || (!slot.Value.Chars.Contains(c) && slot.Value.Chars.Count >= MaxCharsPerFont))
                {
                    if (chunk.Length > 0 && slot is not null)
                    {
                        Page.AddText(chunk.ToString(), size, new PdfPoint(chunkX, baseline), slot.Value.Font);
                        chunkX += TextWidth(chunk.ToString(), face, size);
                        chunk.Clear();
                    }

                    slot = (_builder.AddTrueTypeFont(faces[(int)face].Bytes), new HashSet<char>());
                    _fonts[(int)face] = slot;
                }

                slot.Value.Chars.Add(c);
                chunk.Append(c);
            }

            Page.AddText(chunk.ToString(), size, new PdfPoint(chunkX, baseline), slot!.Value.Font);
        }

        // ----- Tekst, ord og linjer -----

        private List<Segment> Segments(List<MarkdownSpan> spans, double size, bool bold, bool italic, Rgb color) =>
        [
            .. spans.Select(span =>
            {
                var face = span.Code ? Face.Mono : (bold || span.Bold, italic || span.Italic) switch
                {
                    (true, true) => Face.BoldItalic,
                    (true, false) => Face.Bold,
                    (false, true) => Face.Italic,
                    _ => Face.Regular
                };
                return new Segment(Clean(span.Text, face), face, span.Code ? size * InlineCodeScale : size, span.Url is null ? color : LinkColor, span.Url);
            })
        ];

        /// <summary>
        /// Teksten, som skriften kan tegne den: tabulator som mellemrum, uden kontroltegn og tegn uden bredde, og "?" for et tegn, skriften ikke har
        /// (også tegn uden for de første 65.536, fx emoji). Linjeskift (\n) beholdes til ombrydningen.
        /// </summary>
        private string Clean(string text, Face face)
        {
            var font = faces[(int)face];
            var result = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    result.Append('?');
                    i++;
                }
                else if (c is '\n' or ' ')
                {
                    result.Append(c);
                }
                else if (c == '\t')
                {
                    result.Append(' ');
                }
                else if (c is '­' or '​' or '‌' or '‍' or '⁠' or '﻿' || char.IsControl(c) || char.IsSurrogate(c))
                {
                    // Bløde bindestreger, tegn uden bredde og kontroltegn tegnes ikke.
                }
                else if (font.Has(c))
                {
                    result.Append(c);
                }
                else
                {
                    result.Append(char.IsWhiteSpace(c) ? ' ' : '?');
                }
            }

            return result.ToString();
        }

        private static List<Word> Words(List<Segment> segments)
        {
            var words = new List<Word>();
            Word? current = null;
            var space = false;
            var breaks = 0;
            foreach (var segment in segments)
            {
                var text = new StringBuilder();

                void Finish()
                {
                    if (text.Length > 0)
                    {
                        current!.Segments.Add(segment with { Text = text.ToString() });
                        text.Clear();
                    }
                }

                foreach (var c in segment.Text)
                {
                    if (c == '\n' || c == ' ' || (char.IsWhiteSpace(c) && c is not (' ' or ' ' or ' ')))
                    {
                        Finish();
                        current = null;
                        if (c == '\n')
                        {
                            breaks++;
                            space = false;
                        }
                        else
                        {
                            space = true;
                        }

                        continue;
                    }

                    if (current is null)
                    {
                        current = new Word { SpaceBefore = space && breaks == 0, BreaksBefore = breaks };
                        words.Add(current);
                        space = false;
                        breaks = 0;
                    }

                    text.Append(c);
                }

                Finish();
            }

            return words;
        }

        /// <summary>Ordene fordelt på linjer, der højst er width brede. Et ord, der er bredere end en linje, deles mellem tegnene.</summary>
        private List<Line> Wrap(List<Segment> segments, double width)
        {
            var lines = new List<Line>();
            var line = new Line();
            foreach (var word in Words(segments))
            {
                for (var i = 0; i < word.BreaksBefore; i++)
                {
                    lines.Add(line);
                    line = new Line();
                }

                var wordWidth = WordWidth(word);
                var space = word.SpaceBefore && line.Parts.Count > 0 ? SpaceSegment(line.Parts[^1], word.Segments[0]) : null;
                var spaceWidth = space is null ? 0 : TextWidth(space.Text, space.Face, space.Size);
                if (line.Parts.Count > 0 && line.Width + spaceWidth + wordWidth > width)
                {
                    lines.Add(line);
                    line = new Line();
                    space = null;
                }

                if (space is not null)
                {
                    Append(line, space, spaceWidth);
                }

                if (wordWidth <= width)
                {
                    foreach (var segment in word.Segments)
                    {
                        Append(line, segment, TextWidth(segment.Text, segment.Face, segment.Size));
                    }

                    continue;
                }

                // Ordet er bredere end en hel linje: tegn for tegn.
                foreach (var segment in word.Segments)
                {
                    foreach (var c in segment.Text)
                    {
                        var charWidth = faces[(int)segment.Face].Width(c) * segment.Size;
                        if (line.Parts.Count > 0 && line.Width + charWidth > width)
                        {
                            lines.Add(line);
                            line = new Line();
                        }

                        Append(line, segment with { Text = c.ToString() }, charWidth);
                    }
                }
            }

            if (line.Parts.Count > 0 || lines.Count == 0)
            {
                lines.Add(line);
            }

            return lines;
        }

        /// <summary>
        /// Mellemrummet mellem to ord har skriften fra ordet før, men ikke fra kode (et mellemrum med fast bredde er for bredt) og ikke fra et link
        /// (mellemrummet er ikke en del af linket).
        /// </summary>
        private static Segment SpaceSegment(Part previous, Segment next)
        {
            if (previous.Face != Face.Mono && previous.Url is null)
            {
                return new Segment(" ", previous.Face, previous.Size, previous.Color, null);
            }

            if (next.Face != Face.Mono && next.Url is null)
            {
                return new Segment(" ", next.Face, next.Size, next.Color, null);
            }

            return new Segment(" ", previous.Face == Face.Mono && next.Face != Face.Mono ? next.Face : previous.Face, next.Size, Black, null);
        }

        private static void Append(Line line, Segment segment, double width)
        {
            if (line.Parts.Count == 0 || !line.Parts[^1].SameStyle(segment))
            {
                line.Parts.Add(new Part(segment.Face, segment.Size, segment.Color, segment.Url, line.Width));
            }

            line.Parts[^1].Text.Append(segment.Text);
            line.Parts[^1].Width += width;
            line.Width += width;
        }

        /// <summary>En kodelinje delt i stykker, der hver er højst width brede.</summary>
        private IEnumerable<string> SplitToWidth(string text, Face face, double size, double width)
        {
            if (text.Length == 0)
            {
                yield return text;
                yield break;
            }

            var chunk = new StringBuilder();
            var chunkWidth = 0.0;
            foreach (var c in text)
            {
                var charWidth = faces[(int)face].Width(c) * size;
                if (chunk.Length > 0 && chunkWidth + charWidth > width)
                {
                    yield return chunk.ToString();
                    chunk.Clear();
                    chunkWidth = 0;
                }

                chunk.Append(c);
                chunkWidth += charWidth;
            }

            yield return chunk.ToString();
        }

        /// <summary>Teksten afkortet med "…", så den højst er width bred.</summary>
        private string FitWidth(string text, Face face, double size, double width)
        {
            if (TextWidth(text, face, size) <= width)
            {
                return text;
            }

            var ellipsis = faces[(int)face].Has('…') ? "…" : "...";
            var result = new StringBuilder();
            var used = TextWidth(ellipsis, face, size);
            foreach (var c in text)
            {
                used += faces[(int)face].Width(c) * size;
                if (used > width)
                {
                    break;
                }

                result.Append(c);
            }

            return result.ToString().TrimEnd() + ellipsis;
        }

        private double WordWidth(Word word) => word.Segments.Sum(x => TextWidth(x.Text, x.Face, x.Size));

        private double SpaceWidth(Segment segment) => faces[(int)segment.Face].Width(' ') * segment.Size;

        private double TextWidth(string text, Face face, double size)
        {
            var font = faces[(int)face];
            var width = 0.0;
            foreach (var c in text)
            {
                width += font.Width(c);
            }

            return width * size;
        }
    }
}
