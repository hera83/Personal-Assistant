using api.Repositories.MemoryItems.Dtos;

namespace api.Managers.Memories.Dtos;

/// <summary>Søg i hukommelse: de godkendte hukommelser, der passer. Passer intet, er det de nyeste (Newest).</summary>
public class MemorySearchResultDto
{
    /// <summary>Læring og hukommelse er slået fra.</summary>
    public bool Disabled { get; set; }

    /// <summary>Intet passede til søgningen, så Items er de nyeste hukommelser.</summary>
    public bool Newest { get; set; }

    public List<MemoryItemDto> Items { get; set; } = [];
}
