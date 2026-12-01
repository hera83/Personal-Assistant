using api.Data.Models;

namespace api.Repositories.Reminders.Dtos;

public class CreateReminderDto
{
    public string Text { get; set; } = string.Empty;

    /// <summary>Første gang (UTC). Den er også DueAt.</summary>
    public DateTime DueAt { get; set; }

    public ReminderRecurrence Recurrence { get; set; }
    public ReminderSource Source { get; set; }
}
