namespace api.Tools.MemorySearching.Dtos;

/// <summary>Resultatet af Søg i hukommelse til modellen.</summary>
public class MemorySearchResultsDto
{
    public List<MemoryResultDto> Memories { get; set; } = [];
    public string? Note { get; set; }
}
