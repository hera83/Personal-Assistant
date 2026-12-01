using api.Managers.Conversations.Dtos;

namespace api.Dtos.Assistant;

public static class AssistantMapper
{
    public static GetStatusAssistantResponseDto ToGetStatusAssistantResponseDto(this AssistantStatusDto status, bool includeDetails) => new()
    {
        AssistantName = status.AssistantName,
        AvatarVersion = status.AvatarVersion,
        Theme = status.Theme.ToString(),
        State = status.State.ToString(),
        Model = status.ModelName,
        ServerName = status.ServerName,
        ServerType = status.ServerTypeName,
        ServerStatus = status.ServerStatus?.ToString(),
        ServerStatusMessage = includeDetails ? status.ServerStatusMessage : null,
        ServerCheckedAt = status.ServerCheckedAt
    };

    public static PreviewPromptAssistantResponseDto ToPreviewPromptAssistantResponseDto(string prompt) => new() { Prompt = prompt };
}
