namespace api.Infrastructure.AiAdapters.Dtos;

public class AiServerInfoDto
{
    /// <summary>Serverens version, eller null hvis servertypen ikke kan oplyse den.</summary>
    public string? Version { get; set; }

    public int? ModelCount { get; set; }

    /// <summary>
    /// Det, netop denne server kan, når det afhænger af versionen eller af, hvordan serveren er startet (fx llama.cpp i routertilstand).
    /// null betyder alle servertypens kapabiliteter. Gemmes af Test forbindelse og statusjobbet (aiservers.md regel 21).
    /// </summary>
    public AiServerCapabilities? Capabilities { get; set; }

    /// <summary>En bemærkning til administratoren, fx at versionen ikke kendes, så kun det OpenAI-kompatible API bruges.</summary>
    public string? Note { get; set; }
}
