namespace api.Services.Sglang.Dtos.Server;

/// <summary>GET /model_info (før 0.5.6: /get_model_info): modellen og hvad den kan.</summary>
public class ModelInfoResponseDto
{
    public string? ModelPath { get; set; }
    public string? ServedModelName { get; set; }

    /// <summary>false for embeddings- og reward-modeller (startet med --is-embedding).</summary>
    public bool IsGeneration { get; set; } = true;

    /// <summary>Sat, når serveren er startet med --tool-call-parser. Uden den kommer værktøjskald som tekst i svaret.</summary>
    public string? ToolCallParser { get; set; }

    /// <summary>Sat, når serveren er startet med --reasoning-parser.</summary>
    public string? ReasoningParser { get; set; }

    public bool? HasImageUnderstanding { get; set; }
    public bool? HasAudioUnderstanding { get; set; }
    public string? ModelType { get; set; }
}
