namespace api.Dtos.ModelRoles;

/// <summary>VRAM-budgettet for én server.</summary>
public class BudgetDto
{
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public bool HasGpuProfile { get; set; }
    public string GpuSummary { get; set; } = string.Empty;
    public long TotalVramBytes { get; set; }
    public long ReservedVramBytes { get; set; }
    public int SafetyMarginPercent { get; set; }
    public long UsableBytes { get; set; }
    public long UsedBytes { get; set; }
    public bool Incomplete { get; set; }
    /// <summary>Alle rollernes modeller passer i VRAM samtidig.</summary>
    public bool Fits { get; set; }

    /// <summary>De passer ikke samtidig, men serveren kan skifte Tale ind-modellen ud (hvert skift tager tid).</summary>
    public bool SwapRequired { get; set; }
    public List<BudgetModelDto> Models { get; set; } = [];
}
