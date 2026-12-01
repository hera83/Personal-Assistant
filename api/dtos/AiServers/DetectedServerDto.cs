namespace api.Dtos.AiServers;

/// <summary>En servertype, der svarede på adressen.</summary>
public class DetectedServerDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Adressen, serveren skal gemmes med (fx med /v1 for OpenAI-kompatible).</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string? Version { get; set; }
    public int? ModelCount { get; set; }
}
