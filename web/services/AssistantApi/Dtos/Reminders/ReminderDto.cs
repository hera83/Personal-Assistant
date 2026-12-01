namespace web.Services.AssistantApi.Dtos.Reminders;

/// <summary>En påmindelse fra api. Tidspunkterne er UTC. Recurrence er None, Daily, Weekly eller Monthly, Status Active eller Done og Source User eller Assistant.</summary>
public class ReminderDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime DueAt { get; set; }
    public string Recurrence { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LastFiredAt { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
