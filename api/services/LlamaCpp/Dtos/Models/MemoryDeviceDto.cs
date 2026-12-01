namespace api.Services.LlamaCpp.Dtos.Models;

/// <summary>Én enhed: kind er "device" (GPU) eller "host" (RAM). Bytes til vægte (model), KV-cache (context) og beregning (compute).</summary>
public class MemoryDeviceDto
{
    public string Kind { get; set; } = string.Empty;
    public string? Name { get; set; }
    public long Model { get; set; }
    public long Context { get; set; }
    public long Compute { get; set; }
}
