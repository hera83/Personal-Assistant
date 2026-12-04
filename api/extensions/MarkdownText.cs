using System.Text;
using System.Text.RegularExpressions;

namespace api.Extensions;

/// <summary>
/// Fælles hjælpere til at skrive Markdown (step 53), som alle konverteringerne bruger: escaping af tegn, der ellers bliver til fed, kursiv,
/// overskrifter, lister eller tabeller, tekst med fed, kursiv, kode og links (<see cref="Inline"/>), tabeller med lige mange celler, lister med niveau
/// (<see cref="ListState"/>), citater, kodeblokke og en skriver, der sætter blokkene sammen og stopper ved maxChars (<see cref="Writer"/>).
/// Ren hjælper: den læser kun den stream, den får.
/// </summary>
public static partial class MarkdownText
{
    /// <summary>Et stykke tekst med samme formatering. Kodestykker og links er undtaget fra at blive slået sammen med andre.</summary>
    public sealed record Piece(string Text, bool Bold = false, bool Italic = false, bool Strike = false, bool Code = false, string? Url = null);

    /// <summary>Så meget kan en tekstfil højst fylde, før den afvises (hele filen læses ind i hukommelsen).</summary>
    public const int MaxTextBytes = 64 * 1024 * 1024;

    private const string AsciiPunctuation = "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~";

    // ----- Tekst i en linje -----

    /// <summary>Escaper tegn inde i en linje, der ellers bliver til Markdown: \, *, `, _ (undtagen inde i et ord), ~~, &lt;tag, og ](.</summary>
    public static string Escape(string text)
    {
        if (text.Length == 0)
        {
            return text;
        }

        var result = new StringBuilder(text.Length + 8);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var previous = i > 0 ? text[i - 1] : '\0';
            var next = i + 1 < text.Length ? text[i + 1] : '\0';
            switch (c)
            {
                case '\\' when next != '\0' && AsciiPunctuation.Contains(next):
                    result.Append("\\\\");
                    break;
                case '*':
                    result.Append("\\*");
                    break;
                case '`':
                    result.Append("\\`");
                    break;
                case '_' when !(char.IsLetterOrDigit(previous) && char.IsLetterOrDigit(next)):
                    result.Append("\\_");
                    break;
                case '~' when previous == '~' || next == '~':
                    result.Append("\\~");
                    break;
                case '<' when next is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or '/' or '!' or '?':
                    result.Append("\\<");
                    break;
                case ']' when next == '(':
                    result.Append("\\]");
                    break;
                default:
                    result.Append(c);
                    break;
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Escaper starten af hver linje, hvis den ellers bliver til en overskrift (#), et citat (&gt;), en liste (- + 1.), en streg (--- ===) eller en
    /// henvisning ([a]: …), og fjerner mellemrum i starten af linjen (4 mellemrum bliver en kodeblok). Teksten er allerede escaped med <see cref="Escape"/>.
    /// </summary>
    public static string EscapeLineStart(string text)
    {
        if (text.Length == 0)
        {
            return text;
        }

        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimStart(' ', '\t');
            if (line.Length == 0)
            {
                lines[i] = line;
                continue;
            }

            if (HeadingStart().IsMatch(line) || line[0] == '>' || BulletStart().IsMatch(line) || RuleStart().IsMatch(line))
            {
                line = "\\" + line;
            }
            else if (NumberStart().Match(line) is { Success: true } number)
            {
                line = line.Insert(number.Groups[1].Length, "\\");
            }
            else if (ReferenceStart().IsMatch(line))
            {
                line = "\\" + line;
            }

            lines[i] = line;
        }

        return string.Join('\n', lines);
    }

    /// <summary>Tekst, der skal stå som den er: escaped, med escaping af linjestart. Linjeskift bliver bevaret som almindelige linjeskift.</summary>
    public static string Text(string text) => EscapeLineStart(Escape(Clean(text)));

    /// <summary>Kode i en linje med så mange backticks, at koden ikke kan lukke den. Linjeskift bliver til mellemrum.</summary>
    public static string Code(string text)
    {
        var value = text.Replace('\r', ' ').Replace('\n', ' ');
        if (value.Length == 0)
        {
            return string.Empty;
        }

        var longest = 0;
        var run = 0;
        foreach (var c in value)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        var pad = value.StartsWith('`') || value.EndsWith('`') ? " " : string.Empty;
        return fence + pad + value + pad + fence;
    }

    /// <summary>
    /// Et afsnit eller en celle ud fra stykker med fed, kursiv, overstreget, kode og links. Stykker med samme formatering bliver slået sammen
    /// (Word deler en tekst op i mange), mellemrum rykkes uden for fed og kursiv, linjeskift bliver til Markdown-linjeskift (\ og linjeskift).
    /// lineStart: escaper også starten af linjerne (afsnit). I en celle eller en overskrift er det slået fra.
    /// </summary>
    public static string Inline(IEnumerable<Piece> pieces, bool lineStart = true)
    {
        var merged = Merge(pieces);
        TrimEnds(merged);
        var result = new StringBuilder();
        foreach (var piece in merged)
        {
            result.Append(Render(piece));
        }

        var text = LineBreakSpaces().Replace(result.ToString(), "\n");
        text = ManyLineBreaks().Replace(text, "\n").Trim();
        text = text.Replace("\n", "\\\n");
        return lineStart ? EscapeLineStart(text) : text;
    }

    /// <summary>Tekst med fed, kursiv og overstreget omkring teksten og mellemrum uden for. Teksten er allerede escaped.</summary>
    public static string Style(string text, bool bold, bool italic, bool strike)
    {
        if (!bold && !italic && !strike)
        {
            return text;
        }

        var core = text.Trim(' ', '\t', '\n', '\r');
        if (core.Length == 0)
        {
            return text;
        }

        var start = text.IndexOf(core, StringComparison.Ordinal);
        var lead = text[..start];
        var trail = text[(start + core.Length)..];
        var marker = bold && italic ? "***" : bold ? "**" : italic ? "*" : string.Empty;
        var wrapped = marker + core + marker;
        return lead + (strike ? "~~" + wrapped + "~~" : wrapped) + trail;
    }

    private static string Render(Piece piece)
    {
        var text = piece.Code
            ? Code(Clean(piece.Text).Trim())
            : Style(Escape(Clean(piece.Text)), piece.Bold, piece.Italic, piece.Strike);
        if (piece.Url is null || text.Trim().Length == 0)
        {
            return text;
        }

        var core = text.Trim(' ', '\t', '\n', '\r');
        var start = text.IndexOf(core, StringComparison.Ordinal);
        var label = core.Replace("[", "\\[").Replace("]", "\\]");
        var url = piece.Url.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29");
        return text[..start] + "[" + label + "](" + url + ")" + text[(start + core.Length)..];
    }

    private static List<Piece> Merge(IEnumerable<Piece> pieces)
    {
        var items = pieces.Where(x => x.Text.Length > 0).ToList();

        // Et mellemrum mellem to stykker med samme formatering får den formatering, så de bliver ét stykke.
        for (var i = 1; i < items.Count - 1; i++)
        {
            var piece = items[i];
            if (string.IsNullOrWhiteSpace(piece.Text) && !piece.Code && SameStyle(items[i - 1], items[i + 1]) && !items[i - 1].Code)
            {
                items[i] = piece with { Bold = items[i - 1].Bold, Italic = items[i - 1].Italic, Strike = items[i - 1].Strike, Url = items[i - 1].Url };
            }
        }

        var merged = new List<Piece>();
        foreach (var piece in items)
        {
            if (merged.Count > 0 && !piece.Code && SameStyle(merged[^1], piece) && !merged[^1].Code)
            {
                merged[^1] = merged[^1] with { Text = merged[^1].Text + piece.Text };
            }
            else
            {
                merged.Add(piece);
            }
        }

        return merged;
    }

    private static bool SameStyle(Piece a, Piece b) =>
        a.Bold == b.Bold && a.Italic == b.Italic && a.Strike == b.Strike && a.Code == b.Code && a.Url == b.Url;

    private static void TrimEnds(List<Piece> pieces)
    {
        while (pieces.Count > 0 && Clean(pieces[0].Text).Trim().Length == 0)
        {
            pieces.RemoveAt(0);
        }

        while (pieces.Count > 0 && Clean(pieces[^1].Text).Trim().Length == 0)
        {
            pieces.RemoveAt(pieces.Count - 1);
        }
    }

    // ----- Blokke -----

    /// <summary>En overskrift. Linjeskift i teksten bliver til mellemrum. Er teksten tom, er resultatet tomt.</summary>
    public static string Heading(int level, string text)
    {
        var line = text.Replace("\\\n", " ").Replace('\n', ' ').Trim();
        if (line.Length == 0)
        {
            return string.Empty;
        }

        line = ClosingHashes().Replace(line, "$1\\$2");
        return new string('#', Math.Clamp(level, 1, 6)) + " " + line;
    }

    /// <summary>Hver linje som et citat. Tomme linjer bliver til en tom citatlinje.</summary>
    public static string Quote(string markdown) =>
        string.Join('\n', markdown.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(x => x.Length == 0 ? ">" : "> " + x));

    /// <summary>En kodeblok med en række backticks, der er længere end alle dem i koden. language er endelsen eller sproget (tomt: intet sprog).</summary>
    public static string Fence(string code, string? language = null)
    {
        var text = Clean(code).ReplaceLineEndings("\n").TrimEnd('\n', ' ', '\t').TrimStart('\n');
        if (text.Length == 0)
        {
            return string.Empty;
        }

        var longest = 0;
        var run = 0;
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', Math.Max(3, longest + 1));
        var name = language is not null && LanguageName().IsMatch(language) ? language : string.Empty;
        return fence + name + "\n" + text + "\n" + fence;
    }

    /// <summary>
    /// En tabel, hvor første række er overskriften. Alle rækker får lige mange celler, | i en celle bliver \|, og linjeskift bliver &lt;br&gt;.
    /// Cellerne er allerede Markdown (fra <see cref="Inline"/> med lineStart slået fra).
    /// </summary>
    public static string Table(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var columns = rows.Count == 0 ? 0 : rows.Max(x => x.Count);
        if (columns == 0)
        {
            return string.Empty;
        }

        var table = new StringBuilder();
        AppendRow(table, rows[0], columns);
        table.Append('|').Append(string.Concat(Enumerable.Repeat(" --- |", columns))).Append('\n');
        for (var i = 1; i < rows.Count; i++)
        {
            AppendRow(table, rows[i], columns);
        }

        return table.ToString().TrimEnd('\n');
    }

    private static void AppendRow(StringBuilder table, IReadOnlyList<string> row, int columns)
    {
        table.Append("| ");
        for (var c = 0; c < columns; c++)
        {
            if (c > 0)
            {
                table.Append(" | ");
            }

            table.Append(c < row.Count ? Cell(row[c]) : string.Empty);
        }

        table.Append(" |\n");
    }

    private static string Cell(string value) =>
        value.Replace("\r", string.Empty).Replace("\\\n", "<br>").Replace("\n", "<br>").Replace("|", "\\|").Trim();

    /// <summary>Navnet på en kolonne i et regneark: 0 giver A, 25 giver Z og 26 giver AA.</summary>
    public static string ColumnLetters(int index)
    {
        var letters = new StringBuilder();
        for (var n = index + 1; n > 0; n = (n - 1) / 26)
        {
            letters.Insert(0, (char)('A' + (n - 1) % 26));
        }

        return letters.ToString();
    }

    /// <summary>"1 billede" og "3 billeder".</summary>
    public static string Count(int count, string singular, string plural) => $"{count} {(count == 1 ? singular : plural)}";

    // ----- Lister -----

    /// <summary>
    /// Holder styr på niveauer og numre i en liste: hvert punkt får det mellemrum foran, der gør det til et underpunkt af det forrige punkt
    /// (så meget som forældrenes mærker fylder), og linjer, der hører til punktet, rykkes ind under det. <see cref="Reset"/> mellem to lister.
    /// </summary>
    public sealed class ListState
    {
        private const int MaxLevel = 8;
        private readonly List<int> _widths = [];
        private readonly List<int> _numbers = [];
        private readonly List<bool> _ordered = [];

        /// <summary>Punktet som tekst. number er punktets nummer i en nummereret liste: uden det tælles der videre fra det forrige punkt på niveauet.</summary>
        public string Item(int level, bool ordered, string text, int? number = null)
        {
            level = Math.Clamp(level, 0, MaxLevel);
            while (_widths.Count < level)
            {
                _widths.Add(2);
                _numbers.Add(0);
                _ordered.Add(false);
            }

            if (_widths.Count > level + 1)
            {
                var extra = _widths.Count - (level + 1);
                _widths.RemoveRange(level + 1, extra);
                _numbers.RemoveRange(level + 1, extra);
                _ordered.RemoveRange(level + 1, extra);
            }

            var exists = _widths.Count == level + 1;
            var n = 0;
            if (ordered)
            {
                n = number ?? (exists && _ordered[level] ? _numbers[level] + 1 : 1);
            }

            // Skifter en liste på øverste niveau mellem punkter og numre, står der en tom linje foran, så de to lister ikke løber sammen.
            var separate = level == 0 && exists && _ordered[0] != ordered ? "\n" : string.Empty;
            var marker = ordered ? $"{n}. " : "- ";
            var indent = _widths.Take(level).Sum();
            if (exists)
            {
                _widths[level] = marker.Length;
                _numbers[level] = n;
                _ordered[level] = ordered;
            }
            else
            {
                _widths.Add(marker.Length);
                _numbers.Add(n);
                _ordered.Add(ordered);
            }

            var continuation = "\n" + new string(' ', indent + marker.Length);
            return separate + new string(' ', indent) + marker + text.Replace("\n", continuation);
        }

        public void Reset()
        {
            _widths.Clear();
            _numbers.Clear();
            _ordered.Clear();
        }
    }

    // ----- Skriver -----

    /// <summary>
    /// Sætter blokke sammen til et Markdown-dokument med en tom linje mellem blokkene og holder op, når teksten er længere end maxChars,
    /// så en stor fil ikke fylder hukommelsen. <see cref="Finish"/> giver resultatet.
    /// </summary>
    public sealed class Writer(int maxChars)
    {
        private readonly StringBuilder _text = new();
        private bool _endsWithRule;

        /// <summary>Teksten er længere end maxChars, og resten er ikke nødvendig.</summary>
        public bool IsFull => _text.Length > maxChars;

        public bool IsEmpty => _text.Length == 0;

        /// <summary>En blok (afsnit, overskrift, tabel, kodeblok eller et helt citat) med en tom linje før.</summary>
        public void Block(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown) || IsFull)
            {
                return;
            }

            if (_text.Length > 0)
            {
                _text.Append(_text[^1] == '\n' ? "\n" : "\n\n");
            }

            _text.Append(markdown.TrimEnd('\n')).Append('\n');
            _endsWithRule = false;
        }

        /// <summary>En linje lige efter den forrige (et punkt i en liste).</summary>
        public void Line(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown) || IsFull)
            {
                return;
            }

            if (_text.Length > 0 && _text[^1] != '\n')
            {
                _text.Append('\n');
            }

            _text.Append(markdown.TrimEnd('\n')).Append('\n');
            _endsWithRule = false;
        }

        /// <summary>En vandret streg mellem to dele. Aldrig først, to i træk eller sidst.</summary>
        public void Rule()
        {
            if (IsEmpty || _endsWithRule || IsFull)
            {
                return;
            }

            Block("---");
            _endsWithRule = true;
        }

        public MarkdownConversionResult Finish(IReadOnlyList<string>? warnings = null)
        {
            var text = _text.ToString();
            if (_endsWithRule)
            {
                text = text.TrimEnd('\n')[..^3];
            }

            var markdown = Normalize(text);
            var truncated = markdown.Length > maxChars;
            return new MarkdownConversionResult
            {
                Markdown = truncated ? markdown.Truncate(maxChars).TrimEnd() : markdown,
                Warnings = warnings ?? [],
                Truncated = truncated
            };
        }
    }

    // ----- Tekstfiler og fælles tjek -----

    /// <summary>
    /// En hel fil som én kodeblok (JSON, XML, kildekode og indstillinger). Er koden længere end maxChars, afkortes den ved en hel linje, så kodeblokken
    /// stadig bliver lukket. language er sproget efter de tre backticks (tomt: intet sprog).
    /// </summary>
    public static MarkdownConversionResult FencedResult(string code, string? language, int maxChars, IReadOnlyList<string>? warnings = null)
    {
        var text = Clean(code).ReplaceLineEndings("\n").TrimEnd('\n', ' ', '\t').TrimStart('\n');
        var truncated = false;
        if (text.Length > maxChars)
        {
            var cut = text.LastIndexOf('\n', Math.Max(0, maxChars - 1));
            text = cut > 0 ? text[..cut] : text.Truncate(maxChars);
            truncated = true;
        }

        return new MarkdownConversionResult
        {
            Markdown = Fence(text, language),
            Warnings = warnings ?? [],
            Truncated = truncated
        };
    }

    /// <summary>Linjeskift som \n, én blank linje mellem blokkene, ingen mellemrum i enden af linjer og ingen tomme linjer først og sidst. Kodeblokke bliver, som de er.</summary>
    public static string Normalize(string markdown)
    {
        var lines = Clean(markdown).ReplaceLineEndings("\n").Split('\n');
        var result = new List<string>(lines.Length);
        string? fence = null;
        foreach (var raw in lines)
        {
            var line = raw;
            if (fence is null)
            {
                line = line.TrimEnd(' ', '\t');
                if (FenceStart().Match(line) is { Success: true } start)
                {
                    fence = start.Groups[1].Value;
                }
                else if (line.Length == 0 && (result.Count == 0 || result[^1].Length == 0))
                {
                    continue;
                }
            }
            else if (line.TrimStart().StartsWith(fence, StringComparison.Ordinal) && line.Trim().All(x => x == fence[0]))
            {
                fence = null;
            }

            result.Add(line);
        }

        while (result.Count > 0 && result[^1].Length == 0)
        {
            result.RemoveAt(result.Count - 1);
        }

        return string.Join('\n', result);
    }

    /// <summary>Teksten uden kontroltegn, tegn uden bredde, bløde bindestreger, hårde mellemrum (de bliver mellemrum) og surrogater uden par.</summary>
    public static string Clean(string text)
    {
        var dirty = false;
        foreach (var c in text)
        {
            if (NeedsClean(c))
            {
                dirty = true;
                break;
            }
        }

        if (!dirty)
        {
            return text;
        }

        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                result.Append(c).Append(text[++i]);
            }
            else if (c is '\u00a0' or '\u2007' or '\u202f')
            {
                result.Append(' ');
            }
            else if (c is '\u2028' or '\u2029')
            {
                result.Append('\n');
            }
            else if (!NeedsClean(c))
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    private static bool NeedsClean(char c) =>
        c is '\u00ad' or '\u200b' or '\u200c' or '\u200d' or '\ufeff' or '\u00a0' or '\u2007' or '\u202f' or '\u2028' or '\u2029' ||
        (char.IsControl(c) && c is not ('\t' or '\n' or '\r')) || char.IsSurrogate(c);

    /// <summary>Hele streamen som tekst: UTF-8 (også med BOM) eller UTF-16 med BOM, ellers Windows-1252, med \n som linjeskift og uden BOM.</summary>
    public static string ReadText(Stream stream)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxTextBytes)
            {
                throw new ConversionException($"Filen er for stor til at blive læst som tekst (mere end {MaxTextBytes / (1024 * 1024)} MB).");
            }
        }

        return Decode(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)).ReplaceLineEndings("\n");
    }

    public static string Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith<byte>([0xEF, 0xBB, 0xBF]))
        {
            return Encoding.UTF8.GetString(bytes[3..]);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes[2..]);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes[2..]);
        }

        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1252).GetString(bytes);
        }
    }

    /// <summary>Begynder streamen med de bytes? Streamens plads er den samme bagefter.</summary>
    public static bool StartsWith(Stream stream, ReadOnlySpan<byte> signature)
    {
        if (!stream.CanSeek)
        {
            return false;
        }

        var position = stream.Position;
        try
        {
            stream.Position = 0;
            Span<byte> header = stackalloc byte[16];
            var read = stream.Read(header);
            return read >= signature.Length && header[..read].StartsWith(signature);
        }
        finally
        {
            stream.Position = position;
        }
    }

    /// <summary>
    /// Fejlen, når en Word-, Excel- eller PowerPoint-fil ikke kan åbnes: en fil med adgangskode (eller i det gamle format) er en OLE-fil i stedet
    /// for en ZIP-fil, alt andet er en ødelagt fil. kind er "Word-filen", "Excel-filen" eller "PowerPoint-filen".
    /// </summary>
    public static ConversionException OfficeFailure(Stream stream, string kind, Exception exception) =>
        StartsWith(stream, [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1])
            ? new ConversionException($"{kind} er beskyttet med en adgangskode eller er i et gammelt format, og kan ikke læses. Fjern adgangskoden, eller gem filen i det nye format.", exception)
            : new ConversionException($"{kind} kan ikke læses. Den er ødelagt, eller har en anden filtype, end endelsen siger.", exception);

    [GeneratedRegex(@"^#{1,6}(\s|$)")]
    private static partial Regex HeadingStart();

    [GeneratedRegex(@"^[-+](\s|$)")]
    private static partial Regex BulletStart();

    [GeneratedRegex(@"^(-+|=+|_{3,}|\*{3,})\s*$")]
    private static partial Regex RuleStart();

    [GeneratedRegex(@"^(\d{1,9})[.)](\s|$)")]
    private static partial Regex NumberStart();

    [GeneratedRegex(@"^\[[^\]]+\]:\s")]
    private static partial Regex ReferenceStart();

    [GeneratedRegex(@"[ \t]*\n[ \t]*")]
    private static partial Regex LineBreakSpaces();

    [GeneratedRegex(@"\n{2,}")]
    private static partial Regex ManyLineBreaks();

    [GeneratedRegex(@"(\s)(#+)$")]
    private static partial Regex ClosingHashes();

    [GeneratedRegex(@"^[A-Za-z0-9+#._-]{1,30}$")]
    private static partial Regex LanguageName();

    [GeneratedRegex(@"^(`{3,}|~{3,})")]
    private static partial Regex FenceStart();
}
