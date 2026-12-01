using api.Infrastructure.AiAdapters;

namespace api.Managers.AiServers.Dtos;

/// <summary>En servertype, der findes en adapter til.</summary>
public class AiServerTypeDto
{
    public string ServerType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public AiServerCapabilities Capabilities { get; set; }

    /// <summary>false for en indbygget server uden adresse (fx Piper i api). Brugerfladen viser så ikke feltet Adresse.</summary>
    public bool RequiresAddress { get; set; } = true;
}
