namespace api.Services.LmStudio.Dtos.Load;

/// <summary>Svaret, når modellen er indlæst: fx {"type": "llm", "instance_id": "…", "load_time_seconds": 9.099, "status": "loaded"}.</summary>
public class LoadModelResponseDto
{
    public string? InstanceId { get; set; }
    public double? LoadTimeSeconds { get; set; }
    public string? Status { get; set; }
}
