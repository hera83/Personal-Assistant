namespace api.Dtos.Documents;

/// <summary>Rødderne Dokumenthotel, Møder og Projekter med alle mapper.</summary>
public class GetTreeDocumentsResponseDto
{
    public List<TreeItemDto> Roots { get; set; } = [];
}
