namespace api.Dtos.Realtime;

/// <summary>Feltet code i en error-besked, så klienten kan reagere uden at læse teksten.</summary>
public static class RealtimeErrorCodes
{
    public const string Invalid = "invalid";
    public const string NotFound = "not_found";
    public const string AttachmentNotFound = "attachment_not_found";
    public const string Busy = "busy";
    public const string NoModel = "no_model";
    public const string ServerInactive = "server_inactive";
    public const string ModelMissing = "model_missing";
    public const string ServerUnavailable = "server_unavailable";
    public const string Timeout = "timeout";
    public const string ServerError = "server_error";
    /// <summary>Sprogmodellens server fejlede selv undervejs (500 fra serveren), også efter de automatiske nye forsøg (step 87).</summary>
    public const string ServerFailed = "server_failed";

    public const string Unexpected = "unexpected";

    /// <summary>Tale ind er ikke sat op, eller dens server er slået fra (svar på speech_end).</summary>
    public const string SpeechUnavailable = "speech_unavailable";
}
