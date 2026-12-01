using api.Data.Models;

namespace api.Repositories.MemoryItems.Dtos;

public class MemoryItemDto
{
    public Guid Id { get; set; }
    public MemoryCategory Category { get; set; }
    public string Text { get; set; } = string.Empty;
    public MemoryStatus Status { get; set; }
    public MemorySource Source { get; set; }
    public Guid? SourceConversationId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
