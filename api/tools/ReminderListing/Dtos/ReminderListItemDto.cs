namespace api.Tools.ReminderListing.Dtos;

public class ReminderListItemDto
{
    public Guid ReminderId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Næste gang i dansk tid som YYYY-MM-DDTHH:mm.</summary>
    public string DueAt { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;
    public string Recurrence { get; set; } = string.Empty;
}
