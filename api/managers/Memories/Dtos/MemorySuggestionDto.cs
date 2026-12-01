using api.Data.Models;

namespace api.Managers.Memories.Dtos;

/// <summary>Et forslag til hukommelse fra rollen Hukommelse, før det er gemt.</summary>
public class MemorySuggestionDto
{
    public MemoryCategory Category { get; set; }
    public string Text { get; set; } = string.Empty;
}
