namespace api.Dtos.Documents;

public class SearchDocumentsResponseDto
{
    public List<SearchHitItemDto> Hits { get; set; } = [];
}
