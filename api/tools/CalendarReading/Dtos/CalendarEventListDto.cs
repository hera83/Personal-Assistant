namespace api.Tools.CalendarReading.Dtos;

public class CalendarEventListDto
{
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public int Count { get; set; }
    public List<CalendarEventItemDto> Events { get; set; } = [];
    public string? Note { get; set; }
}
