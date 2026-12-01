namespace api.Repositories.PushDevices.Dtos;

/// <summary>Det, der skal til for at sende push til en enhed. Må aldrig logges eller sendes ud af api.</summary>
public class PushTargetDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;

    /// <summary>Antal push i træk, der er fejlet. Enheden slettes ved NotificationManager.MaxPushFailures.</summary>
    public int FailureCount { get; set; }
}
