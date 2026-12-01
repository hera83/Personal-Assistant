namespace api.Managers.AiServers.Dtos;

/// <summary>En model i budgettet. Flere roller kan dele en model.</summary>
public class BudgetItemDto
{
    public Guid AiServerModelId { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public int ContextLength { get; set; }
    public VramSource Source { get; set; }
    public long? BaseBytes { get; set; }
    public long? KvBytes { get; set; }
    public long? TotalBytes { get; set; }

    /// <summary>Modellen bruges kun af roller, der må skiftes ud (Tale ind).</summary>
    public bool Swappable { get; set; }

    /// <summary>Senest målte VRAM og kontekstvinduet, den blev målt ved.</summary>
    public long? MeasuredVramBytes { get; set; }

    public int? MeasuredContextLength { get; set; }

    /// <summary>Beregningen ved det målte kontekstvindue uden målingen (filstørrelse eller det indskrevne), til sammenligning.</summary>
    public long? EstimatedAtMeasuredBytes { get; set; }
}
