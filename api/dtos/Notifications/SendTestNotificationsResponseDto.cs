namespace api.Dtos.Notifications;

public class SendTestNotificationsResponseDto
{
    public int Devices { get; set; }
    public int Sent { get; set; }

    /// <summary>Abonnementer, der var udløbet og er slettet.</summary>
    public int Expired { get; set; }

    public int Failed { get; set; }
    public List<string> Errors { get; set; } = [];
}
