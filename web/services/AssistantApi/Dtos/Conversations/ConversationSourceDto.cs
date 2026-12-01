namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>Et afsnit fra brugerens dokumenter, som svaret fik med. Number er nummeret i svaret, fx [1].</summary>
public class ConversationSourceDto
{
    public int Number { get; set; }
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}
