namespace web.Services.AssistantApi.Dtos.Meetings;

/// <summary>Mødets status i api's kontrakt.</summary>
public static class MeetingStatuses
{
    public const string Ready = "Ready";
    public const string Recording = "Recording";
    public const string Paused = "Paused";
    public const string Stopped = "Stopped";
}
