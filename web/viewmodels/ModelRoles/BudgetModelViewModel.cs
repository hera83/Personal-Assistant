namespace web.ViewModels.ModelRoles;

public class BudgetModelViewModel
{
    public string ModelName { get; set; } = string.Empty;
    public string RolesText { get; set; } = string.Empty;
    public string ContextText { get; set; } = string.Empty;
    public string TotalText { get; set; } = string.Empty;
    public string? PartsText { get; set; }
    public string SourceLabel { get; set; } = string.Empty;
    public string SourceBadgeClass { get; set; } = string.Empty;

    /// <summary>Målt og beregnet side om side, fx "Målt 8,08 GB ved 32k, beregnet uden måling 8,02 GB".</summary>
    public string? ComparisonText { get; set; }
}
