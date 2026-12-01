namespace api.Repositories.AiServerModels.Dtos;

public class CreateAiServerModelDto
{
    public Guid AiServerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
    public bool CapabilitiesSetManually { get; set; }
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public int? ContextLength { get; set; }
    public long? ManualVramBytes { get; set; }
    public string? KvLayoutJson { get; set; }
}
