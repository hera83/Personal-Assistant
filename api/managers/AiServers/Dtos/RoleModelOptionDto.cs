namespace api.Managers.AiServers.Dtos;

/// <summary>En aktiveret model, som en rolle kan bruge.</summary>
public class RoleModelOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public List<string> Capabilities { get; set; } = [];
    public int? ContextLength { get; set; }

    /// <summary>Serveren bestemmer selv kontekstvinduet.</summary>
    public bool FixedContext { get; set; }

    /// <summary>Serveren kan holde modellen indlæst (Hold indlæst).</summary>
    public bool CanKeepLoaded { get; set; }
}
