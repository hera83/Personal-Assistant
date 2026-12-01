namespace api.Services.LocalAi.Dtos.Models;

public class ModelCapabilitiesDto
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Fx "chat", "embeddings", "tools" og "thinking".</summary>
    public List<string> Capabilities { get; set; } = [];

    /// <summary>Fx "text", "image" og "audio".</summary>
    public List<string> InputModalities { get; set; } = [];

    /// <summary>Kontekstvinduet fra modellens konfiguration (context_size).</summary>
    public int? ContextSize { get; set; }
}
