using api.Infrastructure.AiAdapters;
using api.Repositories.AiServers.Dtos;

namespace api.Managers.AiServers.Dtos;

/// <summary>En AI-server med visningsnavnet på dens type og det, dens adapter kan.</summary>
public class AiServerSummaryDto
{
    public AiServerDto Server { get; set; } = new();
    public string TypeDisplayName { get; set; } = string.Empty;
    public AiServerCapabilities Capabilities { get; set; }
}
