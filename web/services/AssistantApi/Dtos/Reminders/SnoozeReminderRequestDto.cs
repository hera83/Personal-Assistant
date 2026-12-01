namespace web.Services.AssistantApi.Dtos.Reminders;

public class SnoozeReminderRequestDto
{
    /// <summary>Næste gang i UTC.</summary>
    public DateTime DueAt { get; set; }
}
