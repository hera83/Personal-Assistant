namespace api.Services.Tgi.Dtos.Server;

/// <summary>GET /info: modellen, grænserne fra opstarten og versionen. Altid åben, også når serveren har en nøgle.</summary>
public class InfoResponseDto
{
    public string ModelId { get; set; } = string.Empty;

    /// <summary>Den største prompt i tokens (--max-input-tokens).</summary>
    public int? MaxInputTokens { get; set; }

    /// <summary>Prompt og svar tilsammen (--max-total-tokens): modellens kontekstvindue.</summary>
    public int? MaxTotalTokens { get; set; }

    /// <summary>"text-generation-router". Genkender TGI.</summary>
    public string? Router { get; set; }

    /// <summary>Fx "3.3.6-dev0". Både 3.3.6 og 3.3.7 melder denne version.</summary>
    public string? Version { get; set; }

    public string? Sha { get; set; }
}
