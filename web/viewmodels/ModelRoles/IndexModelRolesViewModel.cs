namespace web.ViewModels.ModelRoles;

public class IndexModelRolesViewModel
{
    public List<RoleFormViewModel> Roles { get; set; } = [];

    // Kun til visning.
    public List<BudgetViewModel> Budgets { get; set; } = [];
    public List<RoleTestResultViewModel> TestResults { get; set; } = [];
    public bool HasModels { get; set; }
    public bool AnyRoleAssigned { get; set; }

    /// <summary>Søgeindekset med embeddings (step 25), vist under rollen Embeddings. null, når api ikke kunne svare.</summary>
    public EmbeddingStatusViewModel? EmbeddingStatus { get; set; }
    public string? Message { get; set; }
    public string? Error { get; set; }
}
