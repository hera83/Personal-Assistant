namespace web.Services.AssistantApi.Dtos.Calendar;

public class CancelCalendarOccurrenceRequestDto
{
    /// <summary>Dagen (dansk tid), forekomsten begynder.</summary>
    public DateOnly Date { get; set; }
}
