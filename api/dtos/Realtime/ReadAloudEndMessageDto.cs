namespace api.Dtos.Realtime;

/// <summary>Oplæsningen er slut: finished (alt er læst op), stopped (stoppet eller afløst af en ny) eller error med en forklaring i Message.</summary>
public class ReadAloudEndMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ReadAloudEnd;
    public Guid ReadId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Message { get; set; }
}
