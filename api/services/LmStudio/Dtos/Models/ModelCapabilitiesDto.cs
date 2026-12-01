namespace api.Services.LmStudio.Dtos.Models;

public class ModelCapabilitiesDto
{
    public bool? Vision { get; set; }

    /// <summary>Modellen er trænet til værktøjer (native format). Andre modeller kan kalde værktøjer med LM Studio's standardformat.</summary>
    public bool? TrainedForToolUse { get; set; }

    /// <summary>Kun modeller, der tænker (LM Studio 0.4.8 og nyere).</summary>
    public ReasoningDto? Reasoning { get; set; }
}
