namespace api.Dtos.Notifications;

/// <summary>En af brugerens enheder med push. Adressen og nøglerne forlader aldrig api, kun EndpointHash, så browseren kan kende sig selv.</summary>
public class GetDevicesNotificationsResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>SHA-256 af adressen som base64url uden udfyldning.</summary>
    public string EndpointHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public DateTime? LastFailureAt { get; set; }

    /// <summary>Push i træk, der er fejlet. Enheden slettes efter 10.</summary>
    public int FailureCount { get; set; }
}
