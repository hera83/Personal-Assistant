namespace web.ViewModels.ModelRoles;

/// <summary>VRAM-bjælken og modellerne for én server.</summary>
public class BudgetViewModel
{
    public Guid ServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public bool HasGpuProfile { get; set; }
    public string GpuSummary { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public bool Fits { get; set; }

    /// <summary>Passer ikke samtidig, men Tale ind skiftes ud: mærket "Skifter modeller".</summary>
    public bool SwapRequired { get; set; }
    public bool Incomplete { get; set; }
    public List<BarSegmentViewModel> Segments { get; set; } = [];
    public List<BudgetModelViewModel> Models { get; set; } = [];
    public string? ReservedText { get; set; }
    public string? MarginText { get; set; }
    public string? FreeText { get; set; }
}
