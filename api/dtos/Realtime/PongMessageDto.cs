namespace api.Dtos.Realtime;

public class PongMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Pong;
    public string? Id { get; set; }
    public DateTime ServerTimeUtc { get; set; }
}
