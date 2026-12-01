namespace api.Services.LocalAi.Dtos.Server;

public class LoadedModelDto
{
    public string Id { get; set; } = string.Empty;
    public string? Backend { get; set; }

    /// <summary>VRAM i bytes. Kun med Linux DRM, ikke med NVIDIA's egen driver.</summary>
    public long? SizeVram { get; set; }
}
