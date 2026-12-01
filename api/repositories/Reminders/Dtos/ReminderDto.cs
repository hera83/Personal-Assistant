using api.Data.Models;

namespace api.Repositories.Reminders.Dtos;

public class ReminderDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public DateTime StartsAt { get; set; }
    public ReminderRecurrence Recurrence { get; set; }
    public ReminderStatus Status { get; set; }
    public DateTime? LastFiredAt { get; set; }
    public ReminderSource Source { get; set; }
    public DateTime CreatedAt { get; set; }
}
