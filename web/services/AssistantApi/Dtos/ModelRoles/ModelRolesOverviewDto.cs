namespace web.Services.AssistantApi.Dtos.ModelRoles;

/// <summary>Svaret fra GET ModelRoles/GetOverview og PUT ModelRoles/Save.</summary>
public class ModelRolesOverviewDto
{
    public List<RoleDto> Roles { get; set; } = [];
    public List<RoleModelDto> Models { get; set; } = [];
    public List<BudgetDto> Budgets { get; set; } = [];
}
