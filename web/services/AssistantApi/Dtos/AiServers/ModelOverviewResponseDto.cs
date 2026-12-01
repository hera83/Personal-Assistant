namespace web.Services.AssistantApi.Dtos.AiServers;

/// <summary>Svaret fra GET AiServers/GetModels/{id}.</summary>
public class ModelOverviewResponseDto
{
    public AiServerDto Server { get; set; } = new();
    public List<ServerModelDto> Models { get; set; } = [];
    public List<EnabledModelDto> MissingEnabledModels { get; set; } = [];
    public bool LoadedModelsKnown { get; set; }
}
