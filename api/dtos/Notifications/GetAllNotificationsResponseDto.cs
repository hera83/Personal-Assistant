namespace api.Dtos.Notifications;

public class GetAllNotificationsResponseDto
{
    /// <summary>De nyeste først.</summary>
    public List<NotificationItemDto> Items { get; set; } = [];

    public int UnreadCount { get; set; }
}
