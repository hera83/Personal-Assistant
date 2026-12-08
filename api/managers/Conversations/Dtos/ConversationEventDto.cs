using api.Data.Models;

namespace api.Managers.Conversations.Dtos;

/// <summary>En hændelse i et svar, der streames. Kind afgør, hvilke felter der er sat.</summary>
public class ConversationEventDto
{
    public ConversationEventKind Kind { get; set; }
    public Guid? ConversationId { get; set; }
    public bool IsNewConversation { get; set; }
    public Guid? UserMessageId { get; set; }
    public DateTime? UserMessageCreatedAt { get; set; }
    public Guid? AssistantMessageId { get; set; }
    public DateTime? AssistantMessageCreatedAt { get; set; }
    public string? ModelName { get; set; }

    /// <summary>Started og ProjectChanged: samtalens projekt (step 67), null uden projekt.</summary>
    public Guid? ProjectId { get; set; }

    public string? ProjectName { get; set; }

    /// <summary>Started: antal ældre beskeder, der ikke er med i prompten, fordi de ikke kan være i kontekstvinduet.</summary>
    public int DroppedMessages { get; set; }

    /// <summary>Delta: teksten. Audio: sætningen, der læses op, på det første stykke lyd af sætningen (til ekko-filteret, step 27).</summary>
    public string? Text { get; set; }

    /// <summary>Done: Complete, Cancelled eller Failed.</summary>
    public ConversationMessageStatus? Status { get; set; }

    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? DurationMs { get; set; }

    /// <summary>Rejected: hvorfor beskeden ikke blev sendt.</summary>
    public SendMessageRejection? Rejection { get; set; }

    /// <summary>ToolCall og ToolResult: kaldet og (ved ToolResult) resultatet.</summary>
    public ToolCallRecordDto? ToolCall { get; set; }

    /// <summary>Sources: afsnittene fra dokumenterne med deres numre.</summary>
    public List<MessageSourceDto>? Sources { get; set; }

    /// <summary>AudioStart: lydens samplerate (fx 22050 Hz for Piper).</summary>
    public int? SampleRate { get; set; }

    /// <summary>Audio: et stykke lyd som PCM16 mono (little-endian).</summary>
    public ReadOnlyMemory<byte> Audio { get; set; }

    /// <summary>Retrying: hvilket nyt forsøg det er (1, 2 …), og hvor mange der højst laves (step 87).</summary>
    public int? Attempt { get; set; }

    public int? MaxAttempts { get; set; }
}
