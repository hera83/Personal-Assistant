namespace api.Dtos.ModelRoles;

/// <summary>En model i budgettet med grundforbrug, KV-cache og evt. måling.</summary>
public class BudgetModelDto
{
    public Guid AiServerModelId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public int ContextLength { get; set; }

    /// <summary>Measured, Manual, Estimated eller Unknown.</summary>
    public string Source { get; set; } = string.Empty;

    public long? BaseBytes { get; set; }
    public long? KvBytes { get; set; }
    public long? TotalBytes { get; set; }

    /// <summary>Modellen bruges kun af Tale ind og må skiftes ud i VRAM.</summary>
    public bool Swappable { get; set; }
    public long? MeasuredVramBytes { get; set; }
    public int? MeasuredContextLength { get; set; }

    /// <summary>Beregningen ved det målte kontekstvindue uden målingen, til sammenligning med det målte.</summary>
    public long? EstimatedAtMeasuredBytes { get; set; }
}
