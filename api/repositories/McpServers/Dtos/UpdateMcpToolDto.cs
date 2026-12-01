namespace api.Repositories.McpServers.Dtos;

/// <summary>Administratorens valg for ét værktøj.</summary>
public class UpdateMcpToolDto
{
    public Guid ToolId { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsReadOnly { get; set; }
}
