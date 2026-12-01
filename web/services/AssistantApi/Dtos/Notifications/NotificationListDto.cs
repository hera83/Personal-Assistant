namespace web.Services.AssistantApi.Dtos.Notifications;

public class NotificationListDto
{
    public List<NotificationDto> Items { get; set; } = [];
    public int UnreadCount { get; set; }
}
