namespace api.Managers.Documents.Dtos;

/// <summary>En mappe i DocumentCatalogDto med den fulde sti, fx "Dokumenthotel/Opskrifter". Rødderne har ingen ParentId.</summary>
public class DocumentCatalogFolderDto
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
