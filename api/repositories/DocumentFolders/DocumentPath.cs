namespace api.Repositories.DocumentFolders;

/// <summary>
/// Stier i dokumenterne, fx "Dokumenthotel/Projekter/Kundeportal/POC.md": roden først og "/" mellem navnene.
/// Ren hjælper, som repositories, managers og værktøjer bruger. Navne kan aldrig indeholde "/" (DocumentManager tjekker dem).
/// </summary>
public static class DocumentPath
{
    public const char Separator = '/';

    /// <summary>Navnene i stien uden tomme dele og uden mellemrum rundt om, så "/Dokumenthotel//Noter/" giver to navne.</summary>
    public static List<string> Split(string? path) =>
        (path ?? string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public static string Combine(IEnumerable<string> names) => string.Join(Separator, names);

    public static string Combine(string folderPath, string name) => folderPath.Length == 0 ? name : folderPath + Separator + name;

    /// <summary>
    /// Et navn, der ikke er taget (uden forskel på store og små bogstaver): "Noter (2).md", "Noter (3).md" … eller med en tekst,
    /// fx "Noter (gendannet).md". Endelsen bevares for filer.
    /// </summary>
    public static string UniqueName(string name, IEnumerable<string> taken, bool isFile, string? label = null)
    {
        var names = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
        if (!names.Contains(name))
        {
            return name;
        }

        var extension = isFile ? Path.GetExtension(name) : string.Empty;
        var stem = name[..^extension.Length];
        for (var number = label is null ? 2 : 1; ; number++)
        {
            var suffix = label is null ? $" ({number})" : number == 1 ? $" ({label})" : $" ({label} {number})";
            var candidate = stem + suffix + extension;
            if (!names.Contains(candidate))
            {
                return candidate;
            }
        }
    }
}
