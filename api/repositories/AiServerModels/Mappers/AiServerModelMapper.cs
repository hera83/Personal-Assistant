using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.AiServerModels.Dtos;

namespace api.Repositories.AiServerModels.Mappers;

public static class AiServerModelMapper
{
    public static readonly Expression<Func<AiServerModel, AiServerModelDto>> ToDtoExpression = x => new AiServerModelDto
    {
        Id = x.Id,
        AiServerId = x.AiServerId,
        Name = x.Name,
        Capabilities = SplitCapabilities(x.Capabilities),
        CapabilitiesSetManually = x.CapabilitiesSetManually,
        SizeBytes = x.SizeBytes,
        ParameterSize = x.ParameterSize,
        Quantization = x.Quantization,
        ContextLength = x.ContextLength,
        ManualVramBytes = x.ManualVramBytes,
        ManualKvBytesPerToken = x.ManualKvBytesPerToken,
        KvLayoutJson = x.KvLayoutJson,
        MeasuredVramBytes = x.MeasuredVramBytes,
        MeasuredContextLength = x.MeasuredContextLength,
        MeasuredAt = x.MeasuredAt,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<AiServerModel, AiServerModelDto> CompiledToDto = ToDtoExpression.Compile();

    public static AiServerModelDto ToDto(this AiServerModel entity) => CompiledToDto(entity);

    public static AiServerModel ToEntity(this CreateAiServerModelDto dto) => new()
    {
        AiServerId = dto.AiServerId,
        Name = dto.Name.Trim(),
        Capabilities = JoinCapabilities(dto.Capabilities),
        CapabilitiesSetManually = dto.CapabilitiesSetManually,
        SizeBytes = dto.SizeBytes,
        ParameterSize = dto.ParameterSize,
        Quantization = dto.Quantization,
        ContextLength = dto.ContextLength,
        ManualVramBytes = dto.ManualVramBytes,
        KvLayoutJson = dto.KvLayoutJson
    };

    public static void ApplyTo(this UpdateAiServerModelDto dto, AiServerModel entity)
    {
        entity.Capabilities = JoinCapabilities(dto.Capabilities);
        entity.CapabilitiesSetManually = dto.CapabilitiesSetManually;
        entity.ManualVramBytes = dto.ManualVramBytes;
        entity.ManualKvBytesPerToken = dto.ManualKvBytesPerToken;
    }

    /// <summary>Kun felter, serveren oplyser, overskrives. Manglende værdier beholder de gamle.</summary>
    public static void ApplyTo(this UpdateAiServerModelMetadataDto dto, AiServerModel entity)
    {
        entity.SizeBytes = dto.SizeBytes ?? entity.SizeBytes;
        entity.ParameterSize = dto.ParameterSize ?? entity.ParameterSize;
        entity.Quantization = dto.Quantization ?? entity.Quantization;
        entity.ContextLength = dto.ContextLength ?? entity.ContextLength;
        entity.KvLayoutJson = dto.KvLayoutJson ?? entity.KvLayoutJson;
    }

    // Evnerne gemmes kommasepareret med små bogstaver, sorteret og uden dubletter.
    public static string JoinCapabilities(IEnumerable<string> capabilities) =>
        string.Join(',', capabilities.Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 0).Distinct().Order());

    public static List<string> SplitCapabilities(string capabilities) =>
        capabilities.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
