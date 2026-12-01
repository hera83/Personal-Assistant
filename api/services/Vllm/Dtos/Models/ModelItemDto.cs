namespace api.Services.Vllm.Dtos.Models;

public class ModelItemDto
{
    /// <summary>Navnet, modellen kaldes med (--served-model-name, ellers --model).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>"vllm" på alle kort.</summary>
    public string? OwnedBy { get; set; }

    /// <summary>--model (Hugging Face-navn eller sti), eller stien til en LoRA-adapter.</summary>
    public string? Root { get; set; }

    /// <summary>Basismodellens navn på en LoRA-adapter, ellers null.</summary>
    public string? Parent { get; set; }

    /// <summary>Kontekstvinduet, serveren er startet med (--max-model-len). null på LoRA-adaptere.</summary>
    public int? MaxModelLen { get; set; }
}
