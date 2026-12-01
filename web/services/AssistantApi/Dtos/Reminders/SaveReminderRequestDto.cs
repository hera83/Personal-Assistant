namespace web.Services.AssistantApi.Dtos.Reminders;

/// <summary>Opret eller ret: teksten, tidspunktet i UTC (i fremtiden) og gentagelsen.</summary>
public class SaveReminderRequestDto
{
    public string Text { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public string Recurrence { get; set; } = "None";
}
