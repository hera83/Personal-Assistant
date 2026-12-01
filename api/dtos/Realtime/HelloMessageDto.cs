namespace api.Dtos.Realtime;

/// <summary>Sendes af serveren, når forbindelsen er åbnet.</summary>
public class HelloMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Hello;
    public int Protocol { get; set; }
    public Guid UserId { get; set; }
}
