namespace api.Data.Models;

/// <summary>Rødderne i dokumenterne med de navne, der står først i en sti, fx "Dokumenthotel/Projekter/Kundeportal/POC.md".</summary>
public static class DocumentRoots
{
    public const string HotelName = "Dokumenthotel";
    public const string MeetingsName = "Møder";
    public const string ProjectsName = "Projekter";

    /// <summary>Mappen i Dokumenthotel, som vedhæftninger fra samtalen gemmes i.</summary>
    public const string AttachmentsFolderName = "Vedhæftninger";

    public static IReadOnlyList<DocumentRoot> All { get; } = [DocumentRoot.Hotel, DocumentRoot.Meetings, DocumentRoot.Projects];

    public static string Name(DocumentRoot root) => root switch
    {
        DocumentRoot.Hotel => HotelName,
        DocumentRoot.Meetings => MeetingsName,
        DocumentRoot.Projects => ProjectsName,
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, null)
    };

    /// <summary>Roden med navnet uden forskel på store og små bogstaver.</summary>
    public static bool TryParse(string name, out DocumentRoot root)
    {
        foreach (var candidate in All)
        {
            if (string.Equals(Name(candidate), name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                root = candidate;
                return true;
            }
        }

        root = default;
        return false;
    }
}
