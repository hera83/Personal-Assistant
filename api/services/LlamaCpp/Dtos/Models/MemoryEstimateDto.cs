using System.Text.Json.Serialization;

namespace api.Services.LlamaCpp.Dtos.Models;

public class MemoryEstimateDto
{
    [JsonPropertyName("n_ctx")]
    public int? NCtx { get; set; }

    public List<MemoryDeviceDto> Devices { get; set; } = [];
}
