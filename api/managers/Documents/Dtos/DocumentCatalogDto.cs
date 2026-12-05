namespace api.Managers.Documents.Dtos;

/// <summary>
/// Navnene på brugerens mapper og Markdown-dokumenter uden for papirkurven med deres stier (step 62, DocumentLookup.LoadAsync). Uden indhold:
/// det er det, titeltræet og navnesøgningen bygger på.
/// </summary>
public class DocumentCatalogDto
{
    public List<DocumentCatalogFolderDto> Folders { get; set; } = [];
    public List<DocumentCatalogFileDto> Files { get; set; } = [];
}
