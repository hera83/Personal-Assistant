namespace api.Managers.AiServers.Dtos;

/// <summary>VRAM-budgettet for én server med rollernes modeller.</summary>
public class ServerBudgetDto
{
    public Guid AiServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;

    /// <summary>Der er skrevet GPU'er ind for serveren. Ellers kan budgettet ikke beregnes.</summary>
    public bool HasGpuProfile { get; set; }

    public string GpuSummary { get; set; } = string.Empty;
    public long TotalVramBytes { get; set; }
    public long ReservedVramBytes { get; set; }
    public int SafetyMarginPercent { get; set; }

    /// <summary>VRAM til rollernes modeller: det samlede minus det reserverede minus margenen.</summary>
    public long UsableBytes { get; set; }

    /// <summary>Alle rollernes modeller på serveren samtidig.</summary>
    public long UsedBytes { get; set; }

    /// <summary>Modellerne til de roller, der ikke må skiftes ud (alle undtagen Tale ind). De skal kunne ligge i VRAM samtidig.</summary>
    public long ResidentBytes { get; set; }

    /// <summary>Mindst én model kunne ikke beregnes, så det brugte er for lavt.</summary>
    public bool Incomplete { get; set; }

    /// <summary>Alle modellerne passer i VRAM samtidig.</summary>
    public bool Fits { get; set; }

    /// <summary>
    /// Ikke alle passer samtidig, men de roller, der ikke må skiftes ud, gør, og hver model, der må, passer alene: serveren skifter
    /// modellerne ud, og hvert skift tager tid.
    /// </summary>
    public bool SwapRequired { get; set; }

    public List<BudgetItemDto> Items { get; set; } = [];
}
