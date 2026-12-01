namespace api.Dtos.Realtime;

/// <summary>En ny notifikation (step 19, protokol 5), sendt af jobbet til brugerens åbne forbindelser, med antallet af ulæste.</summary>
public class NotificationMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Notification;
    public NotificationItemMessageDto Notification { get; set; } = new();
    public int UnreadCount { get; set; }
}
