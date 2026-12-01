namespace api.Dtos.Logs;

public class SearchLogsResponseDto
{
    public List<LogItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
