namespace api.Data.Models;

/// <summary>
/// En mappe i en brugers dokumenter (repositories/DocumentFolders/). De tre rødder har ParentId = null og navnet fra <see cref="DocumentRoots"/>.
/// En mappe i papirkurven har DeletedAt. Blev den slettet sammen med en overmappe, peger TrashedWithId på den mappe, der blev slettet.
/// </summary>
public class DocumentFolder : EntityBase
{
    public Guid UserId { get; set; }
    public Guid? ParentId { get; set; }
    public DocumentFolder? Parent { get; set; }
    public DocumentRoot Root { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime? DeletedAt { get; set; }
    public Guid? TrashedWithId { get; set; }
}
