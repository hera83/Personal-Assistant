using api.Data.Models;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFolders;

namespace api.Managers.Documents;

/// <summary>
/// Retter stien til en ny mappe eller fil, som en lille model ofte skriver lidt forkert (step 63). Ren hjælper uden I/O.
/// Roden: »Dokumenthotellet«, »Dokument hotel«, »Mine dokumenter« og »Dokumenter« bliver Dokumenthotel, »Møderne« og »Mødet« Møder og
/// »Projekterne« og »Projektet« Projekter. Står »Dokumenter« foran en rod, fjernes det. Uden en rod lægges stien i Dokumenthotel.
/// Endelsen (kun filer): et navn uden endelse får .md, og en tekst- eller Office-endelse (.txt, .docx, .pdf …) skiftes til .md, fordi alle
/// filer i dokumenterne er Markdown (step 54). Andre endelser (fx .xlsx og .png) rettes ikke, så DocumentNames.Validate siger det.
/// Mapper, der findes med et navn, der kun er skrevet lidt anderledes, findes af DocumentManager (EnsureFolderPathAsync), ikke her.
/// </summary>
public static class DocumentPathFixer
{
    // Nøglerne er DocumentNameMatcher.Key: små bogstaver og kun bogstaver og tal.
    private static readonly Dictionary<string, DocumentRoot> RootAliases = new(StringComparer.Ordinal)
    {
        ["dokumenter"] = DocumentRoot.Hotel,
        ["dokumenterne"] = DocumentRoot.Hotel,
        ["minedokumenter"] = DocumentRoot.Hotel,
        ["documents"] = DocumentRoot.Hotel,
        ["mydocuments"] = DocumentRoot.Hotel,
        ["møder"] = DocumentRoot.Meetings,
        ["møderne"] = DocumentRoot.Meetings,
        ["mødet"] = DocumentRoot.Meetings,
        ["meetings"] = DocumentRoot.Meetings,
        ["projekter"] = DocumentRoot.Projects,
        ["projekterne"] = DocumentRoot.Projects,
        ["projektet"] = DocumentRoot.Projects,
        ["projects"] = DocumentRoot.Projects
    };

    // Navne på siden Dokumenter, som kan stå foran en rod (»Dokumenter/Møder/…«).
    private static readonly HashSet<string> PageNames = new(StringComparer.Ordinal) { "dokumenter", "dokumenterne", "minedokumenter", "documents", "mydocuments" };

    // Endelser, der skiftes til .md, og formatet, brugeren kan få med export_document.
    private static readonly Dictionary<string, string?> ReplacedExtensions = new(StringComparer.Ordinal)
    {
        [".txt"] = null,
        [".text"] = null,
        [".markdown"] = null,
        [".mdown"] = null,
        [".rtf"] = "Word",
        [".odt"] = "Word",
        [".doc"] = "Word",
        [".docx"] = "Word",
        [".pdf"] = "PDF"
    };

    /// <summary>Stien rettet, så roden er en af de tre, og en fil hedder .md, og det, der blev rettet.</summary>
    public static DocumentPathFixDto Fix(string? path, bool isFile)
    {
        var names = DocumentPath.Split((path ?? string.Empty).Replace('\\', DocumentPath.Separator).Trim().Trim('"', '\'', '»', '«', '“', '”', '`'));
        var result = new DocumentPathFixDto();
        if (names.Count == 0)
        {
            return result;
        }

        // En fil er det sidste navn, så kun navnene før det kan være en rod.
        var folderCount = isFile ? names.Count - 1 : names.Count;
        if (folderCount >= 2 && PageNames.Contains(DocumentNameMatcher.Key(names[0])) && DocumentRoots.TryParse(names[1], out _))
        {
            result.Changes.Add($"{names[0]} er siden, ikke en mappe, så det er fjernet");
            names.RemoveAt(0);
            folderCount--;
        }

        if (folderCount >= 1 && RootOf(names[0]) is { } root)
        {
            var rootName = DocumentRoots.Name(root);
            if (!string.Equals(names[0], rootName, StringComparison.Ordinal))
            {
                if (!string.Equals(names[0], rootName, StringComparison.OrdinalIgnoreCase))
                {
                    result.Changes.Add($"roden hedder {rootName}");
                }

                names[0] = rootName;
            }
        }
        else
        {
            names.Insert(0, DocumentRoots.HotelName);
            result.Changes.Add($"den ligger i {DocumentRoots.HotelName}, fordi stien ikke startede med {DocumentRoots.HotelName}, {DocumentRoots.MeetingsName} eller {DocumentRoots.ProjectsName}");
        }

        if (isFile)
        {
            var name = names[^1];
            var markdown = name.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase) ? ".markdown" : DocumentNameMatcher.ExtensionOf(name);
            if (markdown is null)
            {
                names[^1] = name + ".md";
                result.Changes.Add("filen fik endelsen .md");
            }
            else if (markdown == ".md" && !name.EndsWith(".md", StringComparison.Ordinal))
            {
                names[^1] = name[..^3] + ".md";
            }
            else if (ReplacedExtensions.TryGetValue(markdown, out var format))
            {
                names[^1] = name[..^markdown.Length] + ".md";
                result.Changes.Add($"endelsen {markdown} blev til .md, fordi alle dokumenter er Markdown" +
                    (format is null ? string.Empty : $" (brug export_document, hvis brugeren vil have den som {format})"));
            }
        }

        result.Names = names;
        return result;
    }

    /// <summary>Beskeden om rettelsen til modellen, fx »Stien "Dokumenthotellet/Noter/Indkøb" blev til "Dokumenthotel/Noter/Indkøb.md": …«.</summary>
    public static string? Describe(string? requested, string actual, IReadOnlyList<string> changes) =>
        changes.Count == 0
            ? null
            : $"Stien \"{requested?.Trim()}\" blev til \"{actual}\": {string.Join("; ", changes)}. Brug den nye sti, når du nævner filen.";

    private static DocumentRoot? RootOf(string name)
    {
        if (DocumentRoots.TryParse(name, out var exact))
        {
            return exact;
        }

        var key = DocumentNameMatcher.Key(name);
        if (key.StartsWith("dokumenthotel", StringComparison.Ordinal) || key.StartsWith("documenthotel", StringComparison.Ordinal) ||
            key.StartsWith("dokumentshotel", StringComparison.Ordinal))
        {
            return DocumentRoot.Hotel;
        }

        return RootAliases.TryGetValue(key, out var root) ? root : null;
    }
}
