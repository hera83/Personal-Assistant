using api.Extensions;

namespace api.Managers.Documents;

/// <summary>
/// Navne på mapper og filer. Et navn bruges aldrig på disken (filer gemmes som &lt;guid&gt;&lt;endelse&gt;), men det må ikke kunne
/// bruges til at gå uden for brugerens mapper i en sti, og det skal kunne bruges som filnavn ved download. Ren hjælper.
/// </summary>
public static class DocumentNames
{
    public const int MaxLength = 200;

    /// <summary>Fejlen, når en fil skal have en anden endelse end .md (step 54).</summary>
    public const string NotMarkdown = "Filer i dokumenterne er Markdown (.md). Giv filen endelsen .md.";

    private static readonly char[] Invalid = ['/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    /// <summary>
    /// Fejlen på dansk, eller null, når navnet er gyldigt. Filer skal have endelsen .md (step 54), eller den endelse, filen allerede
    /// har (keepExtension), fx mødelyd (.ogg), som ikke er Markdown, men godt må flyttes og omdøbes.
    /// </summary>
    public static string? Validate(string? name, bool isFile, string? keepExtension = null)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return "Skriv et navn.";
        }

        if (trimmed.Length > MaxLength)
        {
            return $"Navnet må højst være {MaxLength} tegn.";
        }

        if (trimmed is "." or ".." || trimmed.Trim('.').Length == 0)
        {
            return "Navnet må ikke kun være punktummer.";
        }

        if (trimmed.IndexOfAny(Invalid) >= 0 || trimmed.Any(char.IsControl))
        {
            return "Navnet må ikke indeholde / \\ : * ? \" < > | eller kontroltegn.";
        }

        var extension = DocumentFileHelper.ExtensionOf(trimmed);
        if (isFile && extension != keepExtension && !DocumentFileHelper.IsMarkdown(extension))
        {
            return NotMarkdown;
        }

        return null;
    }
}
