namespace api.Dtos.Realtime;

/// <summary>Svaret er færdigt (complete), stoppet (cancelled) eller fejlet (failed) og gemt.</summary>
public class AssistantDoneMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.AssistantDone;

    /// <summary>null, hvis svaret blev stoppet, før det begyndte.</summary>
    public Guid? MessageId { get; set; }

    public string Status { get; set; } = string.Empty;
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public int? DurationMs { get; set; }
}
