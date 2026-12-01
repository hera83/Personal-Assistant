using api.Data.Models;

namespace api.Repositories.Notifications.Dtos;

/// <summary>En ny notifikation til én bruger (UserId) eller til alle administratorer (Audience = Admins, UserId = null).</summary>
public class CreateNotificationDto
{
    public Guid? UserId { get; set; }
    public NotificationAudience Audience { get; set; } = NotificationAudience.User;
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string? Url { get; set; }

    /// <summary>Den samme hændelse giver kun én notifikation pr. modtager.</summary>
    public string? DedupeKey { get; set; }
}
