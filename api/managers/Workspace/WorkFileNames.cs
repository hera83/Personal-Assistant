namespace api.Managers.Workspace;

/// <summary>
/// Navne på filer i arbejdsmappen: flade navne uden mapper. Et navn bruges aldrig på disken (filer gemmes som &lt;guid&gt;&lt;endelse&gt;), men det
/// skal være et almindeligt filnavn, så assistenten ikke forsøger at bruge stier. Ren hjælper.
/// </summary>
public static class WorkFileNames
{
    public const int MaxLength = 100;

    private static readonly char[] Invalid = ['/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    /// <summary>Fejlen på dansk, eller null, når navnet er gyldigt (efter trim).</summary>
    public static string? Validate(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return "Skriv et navn på filen, fx Rapport-del-1.md.";
        }

        if (trimmed.Length > MaxLength)
        {
            return $"Navnet må højst være {MaxLength} tegn.";
        }

        if (trimmed.Trim('.').Length == 0)
        {
            return "Navnet må ikke kun være punktummer.";
        }

        if (trimmed.IndexOfAny(Invalid) >= 0 || trimmed.Any(char.IsControl))
        {
            return "Arbejdsmappen har ingen mapper, så navnet må ikke indeholde / \\ : * ? \" < > | eller kontroltegn. Brug fx Rapport-del-1.md.";
        }

        return null;
    }

    /// <summary>MIME-typen ud fra endelsen. Alle filer er tekst.</summary>
    public static string ContentTypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".md" => "text/markdown",
        ".csv" => "text/csv",
        ".json" => "application/json",
        _ => "text/plain"
    };
}
