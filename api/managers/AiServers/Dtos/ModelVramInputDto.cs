using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.AiServers.Dtos;

/// <summary>Det, VramCalculator ved om én model.</summary>
public class ModelVramInputDto
{
    public long? SizeBytes { get; set; }
    public long? ManualVramBytes { get; set; }
    public long? ManualKvBytesPerToken { get; set; }
    public AiKvLayoutDto? KvLayout { get; set; }
    public long? MeasuredVramBytes { get; set; }
    public int? MeasuredContextLength { get; set; }
}
