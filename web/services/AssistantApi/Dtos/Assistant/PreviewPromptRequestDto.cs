namespace web.Services.AssistantApi.Dtos.Assistant;

/// <summary>POST Assistant/PreviewPrompt: navnet og Soul'en, eksemplet bygges med.</summary>
public class PreviewPromptRequestDto
{
    public string AssistantName { get; set; } = string.Empty;
    public string Soul { get; set; } = string.Empty;
}
