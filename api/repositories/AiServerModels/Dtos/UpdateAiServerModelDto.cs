namespace api.Repositories.AiServerModels.Dtos;

public class UpdateAiServerModelDto
{
    public List<string> Capabilities { get; set; } = [];
    public bool CapabilitiesSetManually { get; set; }
    public long? ManualVramBytes { get; set; }
    public long? ManualKvBytesPerToken { get; set; }
}
