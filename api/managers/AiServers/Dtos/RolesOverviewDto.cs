namespace api.Managers.AiServers.Dtos;

/// <summary>Modelrollerne, de modeller, de kan bruge, og VRAM-budgettet pr. server.</summary>
public class RolesOverviewDto
{
    public List<RoleStatusDto> Roles { get; set; } = [];
    public List<RoleModelOptionDto> Models { get; set; } = [];
    public List<ServerBudgetDto> Budgets { get; set; } = [];
}
