using api.Repositories.MemoryItems.Dtos;

namespace api.Managers.Memories.Dtos;

public class RememberResultDto
{
    public RememberOutcome Outcome { get; set; }
    public MemoryItemDto? Item { get; set; }
}
