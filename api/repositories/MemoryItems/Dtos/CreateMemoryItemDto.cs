using api.Data.Models;

namespace api.Repositories.MemoryItems.Dtos;

public class CreateMemoryItemDto
{
    public MemoryCategory Category { get; set; } = MemoryCategory.Other;
    public string Text { get; set; } = string.Empty;
    public MemoryStatus Status { get; set; } = MemoryStatus.Approved;
    public MemorySource Source { get; set; } = MemorySource.User;
    public Guid? SourceConversationId { get; set; }
}
