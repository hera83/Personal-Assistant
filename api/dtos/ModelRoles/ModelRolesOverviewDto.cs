namespace api.Dtos.ModelRoles;

/// <summary>Rollerne, modellerne og budgetterne.</summary>
public class ModelRolesOverviewDto
{
    public List<RoleItemDto> Roles { get; set; } = [];
    public List<RoleModelDto> Models { get; set; } = [];
    public List<BudgetDto> Budgets { get; set; } = [];
}
