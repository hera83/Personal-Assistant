namespace api.Dtos.Notifications;

public class NotificationItemDto
{
    public Guid Id { get; set; }

    /// <summary>Reminder, ReportReady, MemorySuggestions, TaskDue, ModelOperation eller ConnectionDown.</summary>
    public string Kind { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>Siden i web, notifikationen handler om.</summary>
    public string? Url { get; set; }

    /// <summary>Notifikationen gik til alle administratorer (en forbindelse eller en modeloperation).</summary>
    public bool ForAdmins { get; set; }

    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
