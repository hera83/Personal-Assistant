namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Resultatet af Find automatisk for én servertype.</summary>
public class AiServerProbeDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Adressen, serveren skal gemmes med (fx med /v1 for OpenAI-kompatible).</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string? Version { get; set; }
    public int? ModelCount { get; set; }
}
