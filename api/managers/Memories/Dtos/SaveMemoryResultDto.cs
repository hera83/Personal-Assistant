using api.Repositories.MemoryItems.Dtos;

namespace api.Managers.Memories.Dtos;

public class SaveMemoryResultDto
{
    public SaveMemoryOutcome Outcome { get; set; }
    public MemoryItemDto? Item { get; set; }
}
