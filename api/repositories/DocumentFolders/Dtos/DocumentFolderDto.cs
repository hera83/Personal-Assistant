using api.Data.Models;

namespace api.Repositories.DocumentFolders.Dtos;

public class DocumentFolderDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? ParentId { get; set; }
    public DocumentRoot Root { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>En af de tre rødder (Dokumenthotel, Møder og Projekter), som ikke kan omdøbes, flyttes eller slettes.</summary>
    public bool IsRoot => ParentId is null;

    public DateTime? DeletedAt { get; set; }
    public Guid? TrashedWithId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
