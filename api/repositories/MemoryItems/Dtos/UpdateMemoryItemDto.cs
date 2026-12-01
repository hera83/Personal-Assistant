using api.Data.Models;

namespace api.Repositories.MemoryItems.Dtos;

public class UpdateMemoryItemDto
{
    public MemoryCategory Category { get; set; } = MemoryCategory.Other;
    public string Text { get; set; } = string.Empty;
}
