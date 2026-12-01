namespace api.Managers.AiServers.Dtos;

/// <summary>En rolle med det valgte, det største mulige kontekstvindue og advarsler.</summary>
public class RoleStatusDto
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RequiredCapability { get; set; } = string.Empty;

    /// <summary>false for roller uden kontekstvindue (Tale ud).</summary>
    public bool UsesContextWindow { get; set; } = true;

    /// <summary>Den valgte model, eller null, når rollen ikke er sat.</summary>
    public Guid? AiServerModelId { get; set; }

    public string? ModelName { get; set; }
    public Guid? AiServerId { get; set; }
    public string? ServerName { get; set; }
    public int? ContextLength { get; set; }
    public string? KeepAlive { get; set; }

    /// <summary>Modellens eget maksimum.</summary>
    public int? ModelMaxContextLength { get; set; }

    /// <summary>Det største kontekstvindue, der passer med de andre roller på serveren. null, hvis det ikke kan beregnes.</summary>
    public int? MaxContextLength { get; set; }

    /// <summary>Serveren bestemmer selv kontekstvinduet (fx vLLM og llama.cpp), så appen ikke kan sætte det.</summary>
    public bool FixedContext { get; set; }

    /// <summary>
    /// Passer rollens model i VRAM sammen med de andre? For en rolle, der må skiftes ud (Tale ind): passer den alene?
    /// null, hvis det ikke kan beregnes.
    /// </summary>
    public bool? Fits { get; set; }

    /// <summary>Rollen må skiftes ud (Tale ind), og dens model kan ikke ligge i VRAM sammen med de andre, så serveren skifter dem ud.</summary>
    public bool SwapsInVram { get; set; }

    public List<string> Warnings { get; set; } = [];
}
