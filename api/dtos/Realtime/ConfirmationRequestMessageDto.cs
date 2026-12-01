using System.Text.Json;

namespace api.Dtos.Realtime;

/// <summary>Et kald, brugeren skal godkende eller afvise. Svaret er confirmation_response med samme callId.</summary>
public class ConfirmationRequestMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.ConfirmationRequest;
    public Guid MessageId { get; set; }
    public string CallId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Hvad kaldet vil gøre, på dansk.</summary>
    public string Description { get; set; } = string.Empty;

    public JsonElement Arguments { get; set; }

    /// <summary>Sekunder, før kaldet afvises af sig selv.</summary>
    public int TimeoutSeconds { get; set; }
}
