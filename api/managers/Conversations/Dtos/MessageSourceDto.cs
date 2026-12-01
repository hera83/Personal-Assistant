namespace api.Managers.Conversations.Dtos;

/// <summary>Et afsnit fra brugerens dokumenter, som svaret fik med (RAG). Number er nummeret, modellen henviser til, fx [1].</summary>
public class MessageSourceDto
{
    public int Number { get; set; }
    public Guid FileId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public int Ordinal { get; set; }
    public string? Heading { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}
