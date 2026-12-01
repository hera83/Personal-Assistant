namespace api.Extensions;

/// <summary>
/// Filtyperne i dokumenterne: Markdown, tekst og CSV (kan rettes og søges i) og PDF og DOCX (kan uploades og hentes, og teksten læses med
/// DocumentTextExtractor, step 25). Typen afgøres af endelsen, og filens første bytes skal passe til den. Ren hjælper.
/// </summary>
public static class DocumentFileHelper
{
    /// <summary>Det største, der kan uploades.</summary>
    public const long MaxUploadBytes = 25L * 1024 * 1024;

    /// <summary>Så mange bytes læses fra starten af en fil for at tjekke typen.</summary>
    public const int HeaderLength = 8;

    private static readonly Dictionary<string, (string ContentType, bool IsText)> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".md"] = ("text/markdown", true),
        [".txt"] = ("text/plain", true),
        [".csv"] = ("text/csv", true),
        [".pdf"] = ("application/pdf", false),
        [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", false)
    };

    /// <summary>De tilladte endelser med punktum, fx ".md".</summary>
    public static IReadOnlyCollection<string> Extensions => Types.Keys;

    /// <summary>Endelsen med punktum og små bogstaver, eller en tom tekst.</summary>
    public static string ExtensionOf(string fileName) => Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsAllowed(string extension) => Types.ContainsKey(extension);

    public static bool IsText(string extension) => Types.TryGetValue(extension, out var type) && type.IsText;

    public static bool IsTextContentType(string contentType) => contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Kan teksten læses: tekstfiler og PDF og DOCX (step 25).</summary>
    public static bool CanReadText(string contentType) => IsTextContentType(contentType) || DocumentTextExtractor.CanExtract(contentType);

    public static string ContentType(string extension) => Types[extension].ContentType;

    /// <summary>
    /// Passer filens første bytes til endelsen? PDF starter med "%PDF-", DOCX er en ZIP-fil ("PK\x03\x04"), og en tekstfil må ikke
    /// indeholde nul-tegn. Resten af en tekstfil tjekkes som UTF-8, mens den gemmes.
    /// </summary>
    public static bool MatchesSignature(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".pdf" => header.StartsWith("%PDF-"u8),
        ".docx" => header.StartsWith("PK\x03\x04"u8),
        _ => IsText(extension) && !header.Contains((byte)0)
    };
}
