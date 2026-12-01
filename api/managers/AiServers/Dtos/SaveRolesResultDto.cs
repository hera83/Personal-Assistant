namespace api.Managers.AiServers.Dtos;

public class SaveRolesResultDto
{
    public SaveRolesOutcome Outcome { get; set; }

    /// <summary>Rolle -> fejlbeskeder.</summary>
    public Dictionary<string, List<string>> Errors { get; set; } = [];

    public RolesOverviewDto? Overview { get; set; }
}
