namespace api.Repositories.PushDevices.Dtos;

/// <summary>En enhed med push til listen under Indstillinger. Uden adressen og nøglerne.</summary>
public class PushDeviceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>SHA-256 af adressen (base64url), så browseren kan kende sin egen enhed uden at få de andres adresser.</summary>
    public string EndpointHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public DateTime? LastFailureAt { get; set; }
    public int FailureCount { get; set; }
}
