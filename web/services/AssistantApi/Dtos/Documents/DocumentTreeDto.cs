namespace web.Services.AssistantApi.Dtos.Documents;

/// <summary>Rødderne Dokumenthotel, Møder og Projekter med alle mapper.</summary>
public class DocumentTreeDto
{
    public List<DocumentTreeItemDto> Roots { get; set; } = [];
}
