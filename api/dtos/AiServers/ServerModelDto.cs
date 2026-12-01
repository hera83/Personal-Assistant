namespace api.Dtos.AiServers;

/// <summary>En model på serveren med VRAM-status og evt. appens aktivering.</summary>
public class ServerModelDto
{
    public string Name { get; set; } = string.Empty;
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public string? Family { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public int? ContextLength { get; set; }

    /// <summary>Evnerne, som serveren oplyser dem. Tom, hvis serveren ikke kan.</summary>
    public List<string> ServerCapabilities { get; set; } = [];

    public bool IsLoaded { get; set; }
    public long? SizeVramBytes { get; set; }
    public long? LoadedSizeBytes { get; set; }
    public int? LoadedContextLength { get; set; }
    public DateTime? LoadedUntil { get; set; }

    /// <summary>Appens aktivering, ellers null.</summary>
    public EnabledModelDto? EnabledModel { get; set; }
}
