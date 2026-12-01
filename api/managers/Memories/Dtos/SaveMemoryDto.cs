using api.Data.Models;

namespace api.Managers.Memories.Dtos;

/// <summary>En hukommelse, brugeren skriver eller retter på siden Hukommelse.</summary>
public class SaveMemoryDto
{
    public MemoryCategory Category { get; set; } = MemoryCategory.Other;
    public string Text { get; set; } = string.Empty;
}
