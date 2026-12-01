using api.Repositories.AiServerModels.Dtos;

namespace api.Managers.AiServers.Dtos;

/// <summary>Modeloversigten for én server: modellerne på serveren flettet med dem, der er aktiveret i appen.</summary>
public class ModelOverviewDto
{
    public AiServerSummaryDto Server { get; set; } = new();
    public List<ModelOverviewItemDto> Models { get; set; } = [];

    /// <summary>Modeller, der er aktiveret i appen, men ikke findes på serveren længere.</summary>
    public List<AiServerModelDto> MissingEnabledModels { get; set; } = [];

    /// <summary>Kan serveren oplyse, hvilke modeller der er indlæst? Ellers er IsLoaded altid false.</summary>
    public bool LoadedModelsKnown { get; set; }
}
