namespace api.Managers.AiServers.Dtos;

/// <summary>Resultatet af Test modeller for én rolle.</summary>
public class RoleTestResultDto
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public double Seconds { get; set; }
    public double? LoadSeconds { get; set; }
    public double? TokensPerSecond { get; set; }

    /// <summary>Kontekstvinduet, serveren faktisk brugte (fx context_length i /api/ps).</summary>
    public int? ContextLength { get; set; }

    public long? MeasuredVramBytes { get; set; }

    /// <summary>Hele modellen ligger i VRAM. false betyder, at en del ligger i RAM og er langsommere.</summary>
    public bool? FullyInVram { get; set; }

    public long? EstimatedVramBytes { get; set; }

    /// <summary>Rollen Samtale: kaldte modellen testværktøjet? null, når modellen eller serveren ikke kan bruge værktøjer.</summary>
    public bool? ToolsOk { get; set; }

    /// <summary>Fejlen fra serveren under testen af værktøjskald, fx at den ikke understøtter værktøjer.</summary>
    public string? ToolsError { get; set; }

    /// <summary>Rollen Tale ind: det, modellen hørte, da testsætningen blev læst op af Tale ud (AiSpeech.TestSentence).</summary>
    public string? Transcript { get; set; }
}
