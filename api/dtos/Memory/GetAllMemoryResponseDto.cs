namespace api.Dtos.Memory;

public class GetAllMemoryResponseDto
{
    /// <summary>Er Læring og hukommelse slået til? Ellers bruges intet af det.</summary>
    public bool LearningAndMemory { get; set; }

    /// <summary>Alle hukommelser og forslag, senest rettet først.</summary>
    public List<MemoryEntryDto> Items { get; set; } = [];
}
