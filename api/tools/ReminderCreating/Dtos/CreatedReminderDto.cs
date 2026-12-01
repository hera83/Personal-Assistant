namespace api.Tools.ReminderCreating.Dtos;

public class CreatedReminderDto
{
    public Guid ReminderId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>I dansk tid som YYYY-MM-DDTHH:mm.</summary>
    public string DueAt { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;
    public string Recurrence { get; set; } = string.Empty;
}
