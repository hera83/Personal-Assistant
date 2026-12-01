using api.Data.Models;

namespace api.Repositories.Conversations.Dtos;

/// <summary>Assistentens svar, når det er færdigt, stoppet eller fejlet.</summary>
public class CompleteConversationMessageDto
{
    public string Content { get; set; } = string.Empty;
    public ConversationMessageStatus Status { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? DurationMs { get; set; }

    /// <summary>Værktøjskaldene i svaret som JSON, eller null.</summary>
    public string? ToolCallsJson { get; set; }
}
