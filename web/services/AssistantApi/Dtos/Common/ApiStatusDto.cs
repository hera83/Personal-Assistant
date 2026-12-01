using web.Services.AssistantApi.Dtos.Assistant;

namespace web.Services.AssistantApi.Dtos.Common;

/// <summary>Resultatet af statustjekket: kan web nå api med sin nøgle og den indloggede brugers kontekst?</summary>
public class ApiStatusDto
{
    public ApiConnectionState State { get; set; }

    /// <summary>Teknisk forklaring til loggen og administratoren (aldrig secrets).</summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>Assistentens status (rollen Samtale og serveren bag den), når api svarede.</summary>
    public AssistantStatusDto? Assistant { get; set; }
}

public enum ApiConnectionState
{
    Connected,
    NotConfigured,
    Unreachable,
    KeyRejected,
    KeyLacksPermission,
    Error
}
