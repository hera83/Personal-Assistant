using api.Data.Models;

namespace api.Repositories.Conversations.Dtos;

public class ConversationMessageDto
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }

    /// <summary>user eller assistant.</summary>
    public string Role { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
    public ConversationMessageStatus Status { get; set; }
    public string? ModelName { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? DurationMs { get; set; }

    /// <summary>Værktøjskaldene i svaret som JSON, eller null.</summary>
    public string? ToolCallsJson { get; set; }

    /// <summary>Afsnittene fra dokumenterne, svaret fik med, som JSON, eller null.</summary>
    public string? SourcesJson { get; set; }

    /// <summary>De vedhæftede filer som JSON, eller null.</summary>
    public string? AttachmentsJson { get; set; }

    /// <summary>"voice", når brugerens besked er sagt, ellers null.</summary>
    public string? Source { get; set; }

    public DateTime CreatedAt { get; set; }
}
