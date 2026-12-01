namespace web.Services.AssistantApi.Dtos.Notifications;

/// <summary>Browserens abonnement: adressen hos push-tjenesten, nøglerne (base64url) og et navn til enheden.</summary>
public class RegisterPushDeviceRequestDto
{
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public string? Name { get; set; }
}
