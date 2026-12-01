namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>Et stykke af et værktøjskald i et streamet svar. Stykkerne samles pr. Index.</summary>
public class ChunkToolCallDto
{
    public int Index { get; set; }
    public string? Id { get; set; }
    public ChatToolCallFunctionDto? Function { get; set; }
}
