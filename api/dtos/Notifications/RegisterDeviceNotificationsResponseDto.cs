namespace api.Dtos.Notifications;

public class RegisterDeviceNotificationsResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EndpointHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
