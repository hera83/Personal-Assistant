namespace web.Services.AssistantApi.Dtos.Notifications;

/// <summary>En af brugerens enheder med push. Adressen forlader aldrig api, kun EndpointHash (SHA-256 som base64url).</summary>
public class PushDeviceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EndpointHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public DateTime? LastFailureAt { get; set; }
    public int FailureCount { get; set; }
}
