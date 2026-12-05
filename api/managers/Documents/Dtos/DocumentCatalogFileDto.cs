namespace api.Managers.Documents.Dtos;

/// <summary>Et Markdown-dokument i DocumentCatalogDto med mappens sti og den fulde sti.</summary>
public class DocumentCatalogFileDto
{
    public Guid Id { get; set; }
    public Guid FolderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public DateTime ContentUpdatedAt { get; set; }
}
