namespace api.Tools.MemorySearching.Dtos;

public class MemoryResultDto
{
    public string Category { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    /// <summary>Senest rettet, på dansk.</summary>
    public string Updated { get; set; } = string.Empty;
}
