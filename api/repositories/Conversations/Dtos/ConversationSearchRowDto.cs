namespace api.Repositories.Conversations.Dtos;

/// <summary>En række fra FTS5-søgningen (Database.SqlQuery). Guid er tekst i SQLite.</summary>
public class ConversationSearchRowDto
{
    public string ConversationId { get; set; } = string.Empty;
    public double Score { get; set; }
    public string? Excerpt { get; set; }
}
