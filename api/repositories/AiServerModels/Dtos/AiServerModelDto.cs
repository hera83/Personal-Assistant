namespace api.Repositories.AiServerModels.Dtos;

public class AiServerModelDto
{
    public Guid Id { get; set; }
    public Guid AiServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
    public bool CapabilitiesSetManually { get; set; }
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public int? ContextLength { get; set; }
    public long? ManualVramBytes { get; set; }
    public long? ManualKvBytesPerToken { get; set; }

    /// <summary>KV-cachens opbygning som JSON (AiKvLayoutDto), eller null.</summary>
    public string? KvLayoutJson { get; set; }

    public long? MeasuredVramBytes { get; set; }
    public int? MeasuredContextLength { get; set; }
    public DateTime? MeasuredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
