namespace web.Services.AssistantApi.Dtos.Notifications;

/// <summary>En notifikation fra api: Kind er Reminder, ReportReady, MemorySuggestions, TaskDue, ModelOperation eller ConnectionDown.</summary>
public class NotificationDto
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>Siden i web, notifikationen handler om.</summary>
    public string? Url { get; set; }

    public bool ForAdmins { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
