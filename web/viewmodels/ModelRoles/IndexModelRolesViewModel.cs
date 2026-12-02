namespace web.ViewModels.ModelRoles;

public class IndexModelRolesViewModel
{
    public List<RoleFormViewModel> Roles { get; set; } = [];

    // Kun til visning.
    public List<BudgetViewModel> Budgets { get; set; } = [];
    public List<RoleTestResultViewModel> TestResults { get; set; } = [];

    /// <summary>Rollerne med en model og uden fejl i den rækkefølge, Test modeller tester dem: roller med samme model efter hinanden.</summary>
    public List<TestRoleViewModel> TestRoles { get; set; } = [];
    public bool HasModels { get; set; }
    public bool AnyRoleAssigned { get; set; }

    /// <summary>Søgeindekset med embeddings (step 25), vist under rollen Embeddings. null, når api ikke kunne svare.</summary>
    public EmbeddingStatusViewModel? EmbeddingStatus { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}
