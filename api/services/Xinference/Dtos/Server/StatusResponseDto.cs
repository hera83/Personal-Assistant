using System.Text.Json;

namespace api.Services.Xinference.Dtos.Server;

/// <summary>GET /status (altid åben): oppetid og workers. Bruges kun til Find automatisk.</summary>
public class StatusResponseDto
{
    public double? Uptime { get; set; }
    public Dictionary<string, JsonElement>? Workers { get; set; }
}
