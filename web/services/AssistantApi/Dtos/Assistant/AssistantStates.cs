namespace web.Services.AssistantApi.Dtos.Assistant;

/// <summary>Værdierne i AssistantStatusDto.State.</summary>
public static class AssistantStates
{
    public const string Ready = "Ready";
    public const string NoModel = "NoModel";
    public const string ServerInactive = "ServerInactive";
    public const string ServerError = "ServerError";
}
