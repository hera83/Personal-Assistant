namespace api.Managers.AiServers.Dtos;

public class UpdateEnabledModelDto
{
    /// <summary>Hent evnerne fra serveren igen i stedet for at bruge Capabilities.</summary>
    public bool UseServerCapabilities { get; set; }

    /// <summary>Evnerne sat i hånden (AiModelCapabilities). Bruges, når UseServerCapabilities er false.</summary>
    public List<string> Capabilities { get; set; } = [];

    public long? ManualVramBytes { get; set; }

    /// <summary>KV-cache pr. token, når modellens metadata mangler.</summary>
    public long? ManualKvBytesPerToken { get; set; }
}
