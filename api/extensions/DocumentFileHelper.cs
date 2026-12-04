using System.Collections.Frozen;
using System.Text;

namespace api.Extensions;

/// <summary>
/// Filerne i dokumenterne (step 54): alle er Markdown (.md). Det, der uploades, vedhæftes i samtalen eller gemmes fra en mail, laves til Markdown
/// med <see cref="MarkdownConverter"/> (step 53), før det gemmes, og navnet får endelsen .md. Den eneste undtagelse er mødelyden (.ogg), som ikke er
/// et dokument. Filer, der er gemt før step 54, laves om af DocumentMarkdownMigrationWorker, og indtil da kan teksten i PDF og DOCX stadig læses
/// (<see cref="CanReadText"/>, step 25). Ren hjælper: den læser kun den stream, den får.
/// </summary>
public static class DocumentFileHelper
{
    /// <summary>Det største, der kan uploades.</summary>
    public const long MaxUploadBytes = 25L * 1024 * 1024;

    /// <summary>Den længste Markdown, en fil kan have (tegn). Den samme grænse gælder i editoren og værktøjerne.</summary>
    public const int MaxMarkdownChars = 1_000_000;

    /// <summary>Så mange bytes læses fra starten af en fil for at tjekke typen.</summary>
    public const int HeaderLength = 8;

    public const string MarkdownExtension = ".md";

    public const string MarkdownContentType = "text/markdown";

    /// <summary>Mødelyden (step 15). Den er systemets egen fil og ikke et dokument, så den beholder sit format.</summary>
    public const string MeetingAudioExtension = ".ogg";

    /// <summary>Kort oversigt over det, der kan uploades, til fejlbeskeder og siden Dokumenter. Hele listen er <see cref="UploadExtensions"/>.</summary>
    public const string UploadTypesText = "Word (.docx), Excel (.xlsx), PowerPoint (.pptx), PDF, HTML, RTF, CSV, JSON, XML, Markdown og tekst- og kodefiler";

    /// <summary>Endelserne, der kan uploades og laves til Markdown, med punktum og sorteret (til <c>accept</c> på siden). Andre tekstfiler kan også uploades.</summary>
    public static IReadOnlyList<string> UploadExtensions => MarkdownConverter.SupportedExtensions;

    /// <summary>
    /// Lyd, video, arkiver og programmer: de er aldrig tekst, så de afvises på navnet, før de hentes eller læses. Ellers ville en lille fil, der
    /// tilfældigvis er gyldig UTF-8 (fx en vedhæftning "Program.exe" med teksten "MZ"), blive en kodeblok.
    /// </summary>
    private static readonly FrozenSet<string> BinaryExtensions = FrozenSet.ToFrozenSet(
    [
        ".exe", ".dll", ".msi", ".com", ".scr", ".sys", ".bin", ".iso", ".img", ".dmg", ".apk", ".jar", ".class", ".so", ".dylib",
        ".zip", ".7z", ".rar", ".gz", ".tgz", ".tar", ".bz2", ".xz", ".cab",
        ".mp3", ".wav", ".ogg", ".oga", ".opus", ".m4a", ".flac", ".aac", ".wma", ".aiff",
        ".mp4", ".m4v", ".mov", ".avi", ".mkv", ".webm", ".wmv", ".mpg", ".mpeg"
    ], StringComparer.Ordinal);

    /// <summary>
    /// Afvises filen på navnet, uanset indholdet? Så gives den danske forklaring, ellers null: gamle Office-formater og billeder
    /// (<see cref="MarkdownConverter.RejectionFor"/>) og lyd, video, arkiver og programmer. Bruges før en mail-vedhæftning hentes og ved upload.
    /// </summary>
    public static string? RejectionFor(string fileName) =>
        MarkdownConverter.RejectionFor(fileName)
        ?? (BinaryExtensions.Contains(ExtensionOf(fileName ?? string.Empty))
            ? "Lyd, video, arkiver og programmer kan ikke laves om til Markdown."
            : null);

    /// <summary>Endelsen med punktum og små bogstaver, eller en tom tekst.</summary>
    public static string ExtensionOf(string fileName) => Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsMarkdown(string extension) => extension == MarkdownExtension;

    public static bool IsMeetingAudio(string extension) => extension == MeetingAudioExtension;

    public static bool IsTextContentType(string contentType) => contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Kan teksten læses: Markdown og, for filer, der endnu ikke er lavet om, tekst, PDF og DOCX (step 25).</summary>
    public static bool CanReadText(string contentType) => IsTextContentType(contentType) || DocumentTextExtractor.CanExtract(contentType);

    /// <summary>Navnet med endelsen .md: "Rapport.docx" bliver "Rapport.md", og et navn uden endelse får .md.</summary>
    public static string MarkdownName(string fileName)
    {
        var name = fileName.Trim();
        var stem = Path.GetFileNameWithoutExtension(name).Trim();
        return (stem.Length > 0 ? stem : name.Trim('.')) + MarkdownExtension;
    }

    /// <summary>Endelsen på originalen, når den ikke var Markdown (fx ".docx", eller en tom tekst for en fil uden endelse), ellers null.</summary>
    public static string? ConvertedFrom(string fileName)
    {
        var extension = ExtensionOf(fileName);
        return IsMarkdown(extension) ? null : extension;
    }

    /// <summary>
    /// Passer filens første bytes til endelsen? PDF starter med "%PDF-", og Word, Excel og PowerPoint er ZIP-filer ("PK\x03\x04"). Tekst og
    /// de andre formater tjekkes af <see cref="MarkdownConverter"/> (nul-tegn og kontroltegn), mens den læser dem.
    /// </summary>
    public static bool MatchesSignature(string extension, ReadOnlySpan<byte> header) => extension switch
    {
        ".pdf" => header.StartsWith("%PDF-"u8),
        ".docx" or ".xlsx" or ".pptx" => header.StartsWith("PK\x03\x04"u8),
        _ => true
    };

    /// <summary>
    /// Laver en fil til Markdown: afviser typer, der aldrig er tekst (<see cref="RejectionFor"/>), tjekker de første bytes mod endelsen og laver den om med <see cref="MarkdownConverter"/> med højst
    /// <see cref="MaxMarkdownChars"/> tegn. Giver <see cref="ConversionException"/> med en dansk besked, når filen ikke kan laves om. Størrelsen tjekkes af kalderen.
    /// </summary>
    public static MarkdownConversionResult ToMarkdown(Stream content, string fileName)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (RejectionFor(fileName) is { } rejection)
        {
            throw new ConversionException(rejection);
        }

        MemoryStream? copy = null;
        try
        {
            var source = content;
            if (!source.CanSeek)
            {
                copy = new MemoryStream();
                source.CopyTo(copy);
                source = copy;
            }

            source.Position = 0;
            var header = new byte[HeaderLength];
            var read = source.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
            source.Position = 0;
            var extension = ExtensionOf(fileName);
            if (read > 0 && !MatchesSignature(extension, header.AsSpan(0, read)))
            {
                throw new ConversionException(extension switch
                {
                    ".pdf" => "Filen er ikke en PDF-fil, selv om endelsen siger det.",
                    ".docx" => "Filen er ikke et Word-dokument (.docx), selv om endelsen siger det.",
                    ".xlsx" => "Filen er ikke et Excel-regneark (.xlsx), selv om endelsen siger det.",
                    _ => "Filen er ikke en PowerPoint-præsentation (.pptx), selv om endelsen siger det."
                });
            }

            return MarkdownConverter.Convert(source, fileName, MaxMarkdownChars);
        }
        finally
        {
            copy?.Dispose();
        }
    }

    /// <summary>Markdown som UTF-8 uden BOM, klar til at blive gemt.</summary>
    public static MemoryStream MarkdownStream(string markdown) => new(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(markdown));
}
