namespace api.Data.Models;

/// <summary>Et grafikkort på en AI-server. Ejes af serveren (repositories/AiServers/).</summary>
public class AiServerGpu : EntityBase
{
    public Guid AiServerId { get; set; }
    public AiServer? AiServer { get; set; }

    /// <summary>Kortets navn, fx "NVIDIA V100".</summary>
    public string Name { get; set; } = string.Empty;

    public long VramBytes { get; set; }
    public int SortOrder { get; set; }
}
