using api.Data.Models;

namespace api.Repositories.Reminders.Dtos;

/// <summary>Ny tekst, tid og gentagelse. Påmindelsen bliver aktiv igen, og gentagelsen regnes fra den nye tid.</summary>
public class UpdateReminderDto
{
    public string Text { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public ReminderRecurrence Recurrence { get; set; }
}
