namespace web.Services.AssistantApi.Dtos.Memory;

/// <summary>Svaret fra Memory/GetAll: alle hukommelser og forslag, senest rettet først.</summary>
public class MemoryOverviewDto
{
    public bool LearningAndMemory { get; set; }
    public List<MemoryEntryDto> Items { get; set; } = [];
}
