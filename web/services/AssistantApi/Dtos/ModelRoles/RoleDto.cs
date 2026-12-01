namespace web.Services.AssistantApi.Dtos.ModelRoles;

public class RoleDto
{
    public string Role { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RequiredCapability { get; set; } = string.Empty;
    public Guid? AiServerModelId { get; set; }
    public string? ModelName { get; set; }
    public Guid? AiServerId { get; set; }
    public string? ServerName { get; set; }
    public int? ContextLength { get; set; }
    public string? KeepAlive { get; set; }
    public int? ModelMaxContextLength { get; set; }
    public int? MaxContextLength { get; set; }
    public bool FixedContext { get; set; }

    /// <summary>Falsk for roller uden kontekstvindue (Tale ud). Så sendes 0.</summary>
    public bool UsesContextWindow { get; set; } = true;
    /// <summary>Passer i VRAM med de andre roller. For Tale ind, som må skiftes ud: passer alene.</summary>
    public bool? Fits { get; set; }

    /// <summary>Tale ind kan ikke ligge i VRAM sammen med de andre roller, så serveren skifter modellerne ud.</summary>
    public bool SwapsInVram { get; set; }
    public List<string> Warnings { get; set; } = [];
}
