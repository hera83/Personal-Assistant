using System.Text.Json;

namespace api.Services.Xinference.Dtos.Models;

/// <summary>En model, der kører. id er modellens uid, som samtalen bruger.</summary>
public class RunningModelDto
{
    public string Id { get; set; } = string.Empty;

    /// <summary>LLM, embedding, rerank, image, audio …</summary>
    public string? ModelType { get; set; }

    /// <summary>embed, generate, chat, tools, vision, audio, omni, reasoning og hybrid.</summary>
    public List<string> ModelAbility { get; set; } = [];

    /// <summary>Modelfamiliens eget kontekstvindue, ikke det, modellen er startet med (det står i /runtime fra v4.2.0).</summary>
    public int? ContextLength { get; set; }

    /// <summary>En tekst som "0_5" eller et tal som 7.</summary>
    public JsonElement? ModelSizeInBillions { get; set; }

    public string? Quantization { get; set; }
    public string? ModelFamily { get; set; }

    /// <summary>VRAM pr. worker og GPU i bytes: {"&lt;worker&gt;": {"0": 9876543210}}. Kun mens der er en frisk måling.</summary>
    public Dictionary<string, JsonElement>? GpuMemory { get; set; }
}
