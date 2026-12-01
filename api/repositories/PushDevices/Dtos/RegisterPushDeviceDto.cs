namespace api.Repositories.PushDevices.Dtos;

public class RegisterPushDeviceDto
{
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
