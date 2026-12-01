namespace web.ViewModels.Memory;

/// <summary>Siden Hukommelse: forslagene, filteret på kategori og det, assistenten husker.</summary>
public class IndexMemoryViewModel
{
    /// <summary>Er Læring og hukommelse slået til? Ellers bruges intet af det.</summary>
    public bool LearningAndMemory { get; set; }

    public List<MemoryChipViewModel> Chips { get; set; } = [];

    /// <summary>Forslag fra samtalerne, der venter på brugeren. Vises altid, uanset filteret.</summary>
    public List<MemoryItemViewModel> Suggestions { get; set; } = [];

    /// <summary>Det godkendte i den valgte kategori.</summary>
    public List<MemoryItemViewModel> Items { get; set; } = [];

    /// <summary>Alt godkendt i alle kategorier.</summary>
    public int ApprovedCount { get; set; }

    public string? Message { get; set; }
    public string? Error { get; set; }
}
