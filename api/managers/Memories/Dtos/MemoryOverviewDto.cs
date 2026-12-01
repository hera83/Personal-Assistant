using api.Repositories.MemoryItems.Dtos;

namespace api.Managers.Memories.Dtos;

/// <summary>Siden Hukommelse: alle brugerens hukommelser og forslag, og om Læring og hukommelse er slået til.</summary>
public class MemoryOverviewDto
{
    public bool LearningAndMemory { get; set; }
    public List<MemoryItemDto> Items { get; set; } = [];
}
