using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace api.Extensions;

/// <summary>
/// Den fælles indgang til konvertering af filer til Markdown (step 53). <see cref="Convert"/> vælger hjælperen ud fra filens endelse: Word, Excel,
/// PowerPoint, PDF, HTML, RTF, CSV/TSV, JSON/XML, Markdown og tekst- og kodefiler. Endelser, der ikke står på listen, læses som tekst, hvis
/// indholdet er gyldig UTF-8 uden nul-tegn, og bliver så en kodeblok med endelsen som sprog. Billeder, gamle Office-formater og andre binære filer
/// afvises med en <see cref="ConversionException"/> med en dansk forklaring, og det samme gør en ødelagt fil, en fil med adgangskode, en scannet PDF
/// uden tekst, en tom fil og en tekst, der er længere end maxChars. Ren hjælper: den læser kun den stream, den får.
/// </summary>
public static class MarkdownConverter
{
    /// <summary>Filer over det her afvises, før de læses, så en meget stor fil ikke fylder hukommelsen.</summary>
    public const long MaxInputBytes = 100L * 1024 * 1024;

    private const int SniffBytes = 8192;

    private enum Kind
    {
        Docx,
        Xlsx,
        Pptx,
        Pdf,
        Html,
        Rtf,
        Csv,
        Tsv,
        Json,
        Xml,
        Markdown,
        PlainText,
        Code
    }

    private sealed record FileType(Kind Kind, string Label, string? Language = null);

    private static readonly Dictionary<string, FileType> Types = BuildTypes();

    /// <summary>Endelserne med punktum og små bogstaver, sorteret (til listen over filer, der kan uploades og laves om).</summary>
    public static IReadOnlyList<string> SupportedExtensions { get; } = [.. Types.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Kan filer med endelsen laves om til Markdown? Endelsen må være med eller uden punktum og med store eller små bogstaver.</summary>
    public static bool IsSupported(string extension) => Types.ContainsKey(NormalizeExtension(extension));

    /// <summary>
    /// Afvises filer med navnet altid, uanset indholdet (gamle Office-formater og billeder)? Så gives den danske forklaring, ellers null. Bruges til at
    /// sige det, før en fil hentes (step 54). Andre endelser kan stadig afvises, når indholdet læses.
    /// </summary>
    public static string? RejectionFor(string fileName) => Rejection(NormalizeExtension(Path.GetExtension(fileName ?? string.Empty)));

    /// <summary>
    /// Laver en fil om til Markdown. Hele streamen læses fra begyndelsen (en stream, der ikke kan søges i, kopieres først). Giver <see cref="ConversionException"/>
    /// med en dansk besked, når filen ikke kan læses eller laves om, eller når teksten er længere end maxChars.
    /// </summary>
    public static MarkdownConversionResult Convert(Stream stream, string fileName, int maxChars)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxChars);

        var extension = NormalizeExtension(Path.GetExtension(fileName ?? string.Empty));
        if (Rejection(extension) is { } rejection)
        {
            throw new ConversionException(rejection);
        }

        MemoryStream? copy = null;
        try
        {
            var source = Seekable(stream, ref copy);
            if (source.Length == 0)
            {
                throw new ConversionException("Filen er tom.");
            }

            var type = Types.GetValueOrDefault(extension);
            MarkdownConversionResult result;
            try
            {
                result = Run(source, extension, type, maxChars);
            }
            catch (Exception ex) when (ex is not (ConversionException or OperationCanceledException or OutOfMemoryException))
            {
                throw new ConversionException($"{type?.Label ?? "Filen"} kan ikke læses. Den er ødelagt, eller har en anden filtype, end endelsen siger.", ex);
            }

            return Check(result, type?.Label ?? "Filen", maxChars);
        }
        finally
        {
            copy?.Dispose();
        }
    }

    private static MarkdownConversionResult Run(Stream source, string extension, FileType? type, int maxChars)
    {
        if (type is null)
        {
            return Unknown(source, extension, maxChars);
        }

        switch (type.Kind)
        {
            case Kind.Docx:
                return DocxMarkdownConverter.ToMarkdown(source, maxChars);
            case Kind.Xlsx:
                return XlsxMarkdownConverter.ToMarkdown(source, maxChars);
            case Kind.Pptx:
                return PptxMarkdownConverter.ToMarkdown(source, maxChars);
            case Kind.Pdf:
                return PdfMarkdownConverter.ToMarkdown(source, maxChars);
        }

        // Resten er tekst. En binær fil med en tekstendelse ville ellers give ulæseligt rod.
        if (LooksBinary(source))
        {
            throw new ConversionException($"Filen indeholder ikke tekst, selv om endelsen {extension} siger det. Tjek, at det er den rigtige fil.");
        }

        return type.Kind switch
        {
            Kind.Html => HtmlMarkdownConverter.ToMarkdown(source, maxChars),
            Kind.Rtf => RtfMarkdownConverter.ToMarkdown(source, maxChars),
            Kind.Csv => CsvMarkdownConverter.ToMarkdown(source, maxChars),
            Kind.Tsv => CsvMarkdownConverter.ToMarkdown(source, maxChars, '\t'),
            Kind.Json => DataMarkdownConverter.JsonToMarkdown(source, maxChars),
            Kind.Xml => DataMarkdownConverter.XmlToMarkdown(source, maxChars),
            Kind.Markdown => Markdown(ReadText(source), maxChars),
            Kind.PlainText => PlainText(ReadText(source), maxChars),
            _ => MarkdownText.FencedResult(ReadText(source), type.Language, maxChars)
        };
    }

    // ----- Tekstfiler -----

    /// <summary>En endelse, der ikke står på listen: tekst, hvis indholdet er gyldig UTF-8 (eller UTF-16 med BOM) uden nul-tegn, ellers afvises filen.</summary>
    private static MarkdownConversionResult Unknown(Stream source, string extension, int maxChars)
    {
        var label = extension.Length > 0 ? $"Filtypen {extension}" : "Filer uden endelse";
        var bytes = ReadBytes(source);
        var utf16 = bytes.AsSpan().StartsWith<byte>([0xFF, 0xFE]) || bytes.AsSpan().StartsWith<byte>([0xFE, 0xFF]);
        if (!utf16 && (LooksBinary(source) || !Utf8.IsValid(bytes)))
        {
            throw new ConversionException($"{label} kan ikke laves om til Markdown. Kun tekstfiler og dokumenter (Word, Excel, PowerPoint, PDF, HTML og RTF) kan konverteres.");
        }

        var language = extension.Length > 1 ? extension[1..] : null;
        return MarkdownText.FencedResult(MarkdownText.Decode(bytes).ReplaceLineEndings("\n"), language, maxChars);
    }

    /// <summary>En Markdown-fil bliver, som den er, kun med \n som linjeskift. Mellemrum i enden af linjer (Markdowns linjeskift) bliver.</summary>
    private static MarkdownConversionResult Markdown(string text, int maxChars)
    {
        var markdown = MarkdownText.Clean(text).ReplaceLineEndings("\n").TrimEnd().TrimStart('\n');
        var truncated = markdown.Length > maxChars;
        return new MarkdownConversionResult
        {
            Markdown = truncated ? markdown.Truncate(maxChars).TrimEnd() : markdown,
            Truncated = truncated
        };
    }

    /// <summary>
    /// En tekstfil bliver afsnit: en tom linje afslutter et afsnit, og linjeskift i et afsnit bliver bevaret som Markdown-linjeskift. Tegn, som
    /// Markdown ellers ville læse som formatering eller lister, escapes, så teksten står, som den blev skrevet.
    /// </summary>
    private static MarkdownConversionResult PlainText(string text, int maxChars)
    {
        var writer = new MarkdownText.Writer(maxChars);
        List<string> lines = [];

        void Flush()
        {
            if (lines.Count > 0)
            {
                writer.Block(string.Join("\\\n", lines));
                lines.Clear();
            }
        }

        foreach (var raw in MarkdownText.Clean(text).ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                Flush();
                if (writer.IsFull)
                {
                    break;
                }
            }
            else
            {
                lines.Add(MarkdownText.Text(line));
            }
        }

        Flush();
        return writer.Finish();
    }

    private static string ReadText(Stream source) => MarkdownText.Decode(ReadBytes(source)).ReplaceLineEndings("\n");

    private static byte[] ReadBytes(Stream source)
    {
        source.Position = 0;
        if (source.Length > MarkdownText.MaxTextBytes)
        {
            throw new ConversionException($"Filen er for stor til at blive læst som tekst (mere end {MarkdownText.MaxTextBytes / (1024 * 1024)} MB).");
        }

        var bytes = new byte[(int)source.Length];
        source.ReadExactly(bytes);
        source.Position = 0;
        return bytes;
    }

    /// <summary>Har starten af filen nul-tegn eller mange kontroltegn? Så er det ikke tekst. UTF-16 med BOM har nul-tegn og er tekst.</summary>
    private static bool LooksBinary(Stream source)
    {
        var position = source.Position;
        try
        {
            source.Position = 0;
            var head = new byte[(int)Math.Min(SniffBytes, source.Length)];
            var read = source.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
            var bytes = head.AsSpan(0, read);
            if (bytes.StartsWith<byte>([0xFF, 0xFE]) || bytes.StartsWith<byte>([0xFE, 0xFF]))
            {
                return false;
            }

            if (bytes.Contains((byte)0))
            {
                return true;
            }

            var control = 0;
            foreach (var b in bytes)
            {
                if (b < 32 && b is not ((byte)'\t' or (byte)'\n' or (byte)'\r' or (byte)'\f' or (byte)0x1b))
                {
                    control++;
                }
            }

            return control * 100 > bytes.Length * 5;
        }
        finally
        {
            source.Position = position;
        }
    }

    // ----- Fælles -----

    private static Stream Seekable(Stream stream, ref MemoryStream? copy)
    {
        if (stream.CanSeek)
        {
            if (stream.Length > MaxInputBytes)
            {
                throw TooLarge();
            }

            stream.Position = 0;
            return stream;
        }

        copy = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            copy.Write(buffer, 0, read);
            if (copy.Length > MaxInputBytes)
            {
                throw TooLarge();
            }
        }

        copy.Position = 0;
        return copy;
    }

    private static ConversionException TooLarge() =>
        new($"Filen er for stor til at blive lavet om til Markdown (mere end {MaxInputBytes / (1024 * 1024)} MB).");

    private static MarkdownConversionResult Check(MarkdownConversionResult result, string label, int maxChars)
    {
        if (result.Truncated)
        {
            throw new ConversionException($"{label} er for lang til at blive lavet om til Markdown. Teksten er mere end {Thousands(maxChars)} tegn.");
        }

        if (string.IsNullOrWhiteSpace(result.Markdown))
        {
            var reasons = result.Warnings.Count > 0 ? " " + string.Join(" ", result.Warnings) : string.Empty;
            throw new ConversionException($"{label} har ingen tekst, der kan laves om til Markdown.{reasons}");
        }

        return result;
    }

    private static string Thousands(int value) => value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');

    private static string NormalizeExtension(string? extension)
    {
        var value = (extension ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Length == 0 || value == ".")
        {
            return string.Empty;
        }

        return value[0] == '.' ? value : "." + value;
    }

    /// <summary>Formater, der kendes, men ikke kan læses: svaret er en forklaring på, hvad brugeren kan gøre.</summary>
    private static string? Rejection(string extension) => extension switch
    {
        ".doc" or ".dot" => "Det gamle Word-format (.doc) kan ikke læses. Gem filen som .docx, og prøv igen.",
        ".xls" or ".xlt" => "Det gamle Excel-format (.xls) kan ikke læses. Gem filen som .xlsx, og prøv igen.",
        ".ppt" or ".pps" => "Det gamle PowerPoint-format (.ppt) kan ikke læses. Gem filen som .pptx, og prøv igen.",
        ".odt" => "OpenDocument-filer (.odt) kan ikke læses. Gem filen som .docx, og prøv igen.",
        ".ods" => "OpenDocument-filer (.ods) kan ikke læses. Gem filen som .xlsx, og prøv igen.",
        ".odp" => "OpenDocument-filer (.odp) kan ikke læses. Gem filen som .pptx, og prøv igen.",
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".tif" or ".tiff" or ".heic" or ".ico" =>
            "Billeder kan ikke laves om til Markdown. Der er ingen tekstgenkendelse (OCR), så teksten i et billede kan ikke læses.",
        _ => null
    };

    private static Dictionary<string, FileType> BuildTypes()
    {
        var types = new Dictionary<string, FileType>(StringComparer.Ordinal)
        {
            [".docx"] = new(Kind.Docx, "Word-filen"),
            [".xlsx"] = new(Kind.Xlsx, "Excel-filen"),
            [".pptx"] = new(Kind.Pptx, "PowerPoint-filen"),
            [".pdf"] = new(Kind.Pdf, "PDF-filen"),
            [".html"] = new(Kind.Html, "HTML-filen"),
            [".htm"] = new(Kind.Html, "HTML-filen"),
            [".xhtml"] = new(Kind.Html, "HTML-filen"),
            [".rtf"] = new(Kind.Rtf, "RTF-filen"),
            [".csv"] = new(Kind.Csv, "CSV-filen"),
            [".tsv"] = new(Kind.Tsv, "TSV-filen"),
            [".json"] = new(Kind.Json, "JSON-filen"),
            [".xml"] = new(Kind.Xml, "XML-filen"),
            [".xsd"] = new(Kind.Xml, "XML-filen"),
            [".xsl"] = new(Kind.Xml, "XML-filen"),
            [".xslt"] = new(Kind.Xml, "XML-filen"),
            [".svg"] = new(Kind.Xml, "SVG-filen"),
            [".rss"] = new(Kind.Xml, "XML-filen"),
            [".md"] = new(Kind.Markdown, "Markdown-filen"),
            [".markdown"] = new(Kind.Markdown, "Markdown-filen"),
            [".txt"] = new(Kind.PlainText, "Tekstfilen"),
            [".text"] = new(Kind.PlainText, "Tekstfilen")
        };

        // Tekstfiler, der står som en kodeblok. Sproget er det, Markdown-læsere kender efter de tre backticks (tomt: intet sprog).
        var code = new Dictionary<string, string?>
        {
            [".log"] = null,
            [".conf"] = null,
            [".yaml"] = "yaml",
            [".yml"] = "yaml",
            [".toml"] = "toml",
            [".ini"] = "ini",
            [".cfg"] = "ini",
            [".properties"] = "properties",
            [".sql"] = "sql",
            [".cs"] = "csharp",
            [".csx"] = "csharp",
            [".vb"] = "vbnet",
            [".fs"] = "fsharp",
            [".js"] = "javascript",
            [".mjs"] = "javascript",
            [".jsx"] = "jsx",
            [".ts"] = "typescript",
            [".tsx"] = "tsx",
            [".py"] = "python",
            [".java"] = "java",
            [".kt"] = "kotlin",
            [".go"] = "go",
            [".rs"] = "rust",
            [".rb"] = "ruby",
            [".php"] = "php",
            [".c"] = "c",
            [".h"] = "c",
            [".cpp"] = "cpp",
            [".hpp"] = "cpp",
            [".swift"] = "swift",
            [".lua"] = "lua",
            [".r"] = "r",
            [".sh"] = "bash",
            [".bat"] = "batch",
            [".cmd"] = "batch",
            [".ps1"] = "powershell",
            [".css"] = "css",
            [".scss"] = "scss",
            [".less"] = "less",
            [".cshtml"] = "razor",
            [".razor"] = "razor",
            [".vue"] = "vue",
            [".graphql"] = "graphql",
            [".proto"] = "protobuf",
            [".diff"] = "diff",
            [".patch"] = "diff",
            [".tex"] = "latex"
        };

        foreach (var (extension, language) in code)
        {
            types[extension] = new FileType(Kind.Code, "Filen", language);
        }

        return types;
    }
}
