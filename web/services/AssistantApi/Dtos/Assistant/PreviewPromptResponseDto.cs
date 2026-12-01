namespace web.Services.AssistantApi.Dtos.Assistant;

public class PreviewPromptResponseDto
{
    /// <summary>Systembeskeden, som en ny samtale ville starte med.</summary>
    public string Prompt { get; set; } = string.Empty;
}
