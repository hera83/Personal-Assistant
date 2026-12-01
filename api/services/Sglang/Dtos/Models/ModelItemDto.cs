namespace api.Services.Sglang.Dtos.Models;

public class ModelItemDto
{
    public string Id { get; set; } = string.Empty;

    /// <summary>"sglang" på alle kort.</summary>
    public string? OwnedBy { get; set; }

    /// <summary>Basismodellens navn på en LoRA-adapter, ellers null.</summary>
    public string? Parent { get; set; }

    /// <summary>Kontekstvinduet, serveren er startet med. null på LoRA-adaptere.</summary>
    public int? MaxModelLen { get; set; }
}
