namespace api.Dtos.Realtime;

/// <summary>Antallet af ulæste notifikationer har ændret sig (step 19, protokol 5), fx fordi brugeren har læst dem på en anden enhed.</summary>
public class NotificationCountMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.NotificationCount;
    public int UnreadCount { get; set; }
}
