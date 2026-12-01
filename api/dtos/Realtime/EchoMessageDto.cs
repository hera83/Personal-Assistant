namespace api.Dtos.Realtime;

public class EchoMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Echo;
    public string Text { get; set; } = string.Empty;
}
