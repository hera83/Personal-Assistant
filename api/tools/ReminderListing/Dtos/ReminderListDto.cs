namespace api.Tools.ReminderListing.Dtos;

public class ReminderListDto
{
    /// <summary>De aktive påmindelser, den næste først.</summary>
    public List<ReminderListItemDto> Reminders { get; set; } = [];

    public int Count { get; set; }
}
