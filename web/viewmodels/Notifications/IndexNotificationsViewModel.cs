namespace web.ViewModels.Notifications;

public class IndexNotificationsViewModel
{
    /// <summary>De nyeste først.</summary>
    public List<NotificationItemViewModel> Items { get; set; } = [];

    public int UnreadCount { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}
