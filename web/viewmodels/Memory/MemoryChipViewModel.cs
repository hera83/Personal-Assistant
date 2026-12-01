namespace web.ViewModels.Memory;

/// <summary>Et filter øverst på siden, fx "Personer (5)".</summary>
public class MemoryChipViewModel
{
    /// <summary>Kategorien i adressen (?kategori=personer), eller null for Alle.</summary>
    public string? Slug { get; set; }

    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public bool Active { get; set; }
}
