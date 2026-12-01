namespace api.Tools.DocumentReading.Dtos;

public class SearchResultsDto
{
    public string Query { get; set; } = string.Empty;
    public List<SearchHitDto> Hits { get; set; } = [];
}
