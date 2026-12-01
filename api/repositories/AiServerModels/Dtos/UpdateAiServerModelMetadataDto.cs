namespace api.Repositories.AiServerModels.Dtos;

/// <summary>Modellens metadata fra serveren, hentet igen.</summary>
public class UpdateAiServerModelMetadataDto
{
    public long? SizeBytes { get; set; }
    public string? ParameterSize { get; set; }
    public string? Quantization { get; set; }
    public int? ContextLength { get; set; }
    public string? KvLayoutJson { get; set; }
}
