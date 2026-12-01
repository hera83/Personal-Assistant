namespace api.Repositories.MemoryItems.Dtos;

/// <summary>En række fra FTS5-søgningen (Database.SqlQuery). Guid er tekst i SQLite.</summary>
public class MemorySearchRowDto
{
    public string MemoryItemId { get; set; } = string.Empty;
    public double Score { get; set; }
}
