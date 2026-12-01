namespace api.Data.Models;

/// <summary>En modelrolle (AiModelRoles), fx Samtale: hvilken aktiveret model assistenten bruger, med hvilket kontekstvindue.</summary>
public class ModelRole : EntityBase
{
    /// <summary>Rollens nøgle, fx "Chat" (AiModelRoles). Unik.</summary>
    public string Role { get; set; } = string.Empty;

    public Guid AiServerModelId { get; set; }
    public AiServerModel? AiServerModel { get; set; }

    /// <summary>Kontekstvinduet i tokens, som sendes til serveren og er budgettet, når prompten bygges.</summary>
    public int ContextLength { get; set; }

    /// <summary>Hvor længe modellen bliver i VRAM efter brug (Ollama keep_alive, fx "30m" eller "-1"). null = serverens standard.</summary>
    public string? KeepAlive { get; set; }
}
