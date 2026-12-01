using api.Data.Models;

namespace api.Repositories.Notifications.Dtos;

public class NotificationDto
{
    public Guid Id { get; set; }

    /// <summary>Modtageren, eller null for en notifikation til alle administratorer, som jobbet ikke har delt ud endnu.</summary>
    public Guid? UserId { get; set; }

    public NotificationAudience Audience { get; set; }
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string? Url { get; set; }
    public string? DedupeKey { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
