namespace api.Repositories.MailMessages.Dtos;

/// <summary>En række fra FTS5-søgningen (Database.SqlQuery). Guid er tekst i SQLite.</summary>
public class MailSearchRowDto
{
    public string MailMessageId { get; set; } = string.Empty;
    public double Score { get; set; }
}
