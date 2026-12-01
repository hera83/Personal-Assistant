namespace api.Managers.McpServers.Dtos;

public enum McpToolCallOutcome
{
    Success,

    /// <summary>Værktøjet er slået fra, væk fra serveren, eller serveren er slået fra eller slettet, siden listen blev hentet.</summary>
    NotAvailable
}
