namespace api.Data.Models;

/// <summary>
/// En fil i en brugers dokumenter (repositories/DocumentFiles/, som ejer både rækken og filen i app_files/DocumentFiles/).
/// Name er filens navn, som brugeren ser og kan omdøbe, og OriginalFileName er navnet ved upload (files.md regel 4).
/// En fil i papirkurven har DeletedAt. Blev den slettet sammen med en mappe, peger TrashedWithId på den mappe.
/// </summary>
public class DocumentFile : EntityBase
{
    public Guid UserId { get; set; }
    public Guid FolderId { get; set; }
    public DocumentFolder? Folder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Hvor filen kommer fra. Ændres ikke, når filen rettes, så en uploadet fil altid regnes som indhold udefra.</summary>
    public DocumentSource Source { get; set; }

    /// <summary>Hvem der skrev det nuværende indhold (brugeren, assistenten eller samme kilde som filen).</summary>
    public DocumentSource ContentSource { get; set; }

    /// <summary>Det nuværende versionsnummer. Starter med 1 og stiger, hver gang indholdet ændres.</summary>
    public int Version { get; set; } = 1;

    /// <summary>Hvornår indholdet sidst blev ændret (UpdatedAt ændres også ved omdøbning og flytning).</summary>
    public DateTime ContentUpdatedAt { get; set; }

    public DocumentIndexState IndexState { get; set; } = DocumentIndexState.Pending;
    public DateTime? DeletedAt { get; set; }
    public Guid? TrashedWithId { get; set; }
}
