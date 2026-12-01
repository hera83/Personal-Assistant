namespace api.Dtos.AiServers;

public class DetectAiServersResponseDto
{
    /// <summary>Servertyperne, der svarede, den mest specifikke først. Tom, hvis ingen svarede.</summary>
    public List<DetectedServerDto> Suggestions { get; set; } = [];
}
