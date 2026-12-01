namespace api.Dtos.Realtime;

/// <summary>En fejl i en besked. Forbindelsen forbliver åben.</summary>
public class ErrorMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.Error;

    /// <summary>HTTP-statuskoden, fejlen svarer til, fx 400, 404, 502 eller 504.</summary>
    public int Status { get; set; }

    /// <summary>Fejlens art (RealtimeErrorCodes), fx no_model eller server_unavailable.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>En besked til brugeren uden interne detaljer.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Den tekniske besked. Kun til administratorer og i Development.</summary>
    public string? Detail { get; set; }

    /// <summary>Typen på den besked fra klienten, fejlen gælder, fx user_message eller warmup.</summary>
    public string? ReplyTo { get; set; }

    /// <summary>Assistentens svar, fejlen afbrød, hvis det var begyndt.</summary>
    public Guid? MessageId { get; set; }
}
