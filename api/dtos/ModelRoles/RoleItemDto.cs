namespace api.Dtos.ModelRoles;

/// <summary>En modelrolle med valget, det største mulige kontekstvindue og advarsler.</summary>
public class RoleItemDto
{
    /// <summary>Chat, Memory, Embeddings, Documents, SpeechIn, SpeechOut eller Transcription.</summary>
    public string Role { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Evnen, modellen skal have: completion, embedding, audio (Tale ind) eller speech (Tale ud).</summary>
    public string RequiredCapability { get; set; } = string.Empty;

    /// <summary>false for Tale ud, som ikke har noget kontekstvindue. Så vises feltet ikke, og der gemmes 0.</summary>
    public bool UsesContextWindow { get; set; } = true;

    public Guid? AiServerModelId { get; set; }
    public string? ModelName { get; set; }
    public Guid? AiServerId { get; set; }
    public string? ServerName { get; set; }
    public int? ContextLength { get; set; }

    /// <summary>Hold indlæst, fx "30m", "-1" (altid) eller null (serverens standard).</summary>
    public string? KeepAlive { get; set; }

    public int? ModelMaxContextLength { get; set; }

    /// <summary>Det største kontekstvindue, der passer i VRAM med de andre roller på serveren. null, hvis det ikke kan beregnes.</summary>
    public int? MaxContextLength { get; set; }

    public bool FixedContext { get; set; }

    /// <summary>Passer i VRAM med de andre roller. For Tale ind, som må skiftes ud: passer alene.</summary>
    public bool? Fits { get; set; }

    /// <summary>Tale ind kan ikke ligge i VRAM sammen med de andre roller, så serveren skifter modellerne ud.</summary>
    public bool SwapsInVram { get; set; }
    public List<string> Warnings { get; set; } = [];
}
