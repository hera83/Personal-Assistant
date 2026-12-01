namespace api.Dtos.McpServers;

/// <summary>Valget for ét værktøj: aktiveret og kun læsning.</summary>
public class McpToolChoiceDto
{
    public Guid Id { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsReadOnly { get; set; }
}
