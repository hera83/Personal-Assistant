namespace api.Dtos.AiServers;

public class GetModelsAiServersResponseDto
{
    public AiServerItemDto Server { get; set; } = new();
    public List<ServerModelDto> Models { get; set; } = [];

    /// <summary>Modeller, der er aktiveret i appen, men ikke findes på serveren længere.</summary>
    public List<EnabledModelDto> MissingEnabledModels { get; set; } = [];

    /// <summary>Kan serveren oplyse, hvilke modeller der er indlæst?</summary>
    public bool LoadedModelsKnown { get; set; }
}
