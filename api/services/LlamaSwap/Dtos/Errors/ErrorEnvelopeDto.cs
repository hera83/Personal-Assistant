namespace api.Services.LlamaSwap.Dtos.Errors;

/// <summary>llama-swap's egne fejl har src "llama-swap" ved siden af OpenAI's error-objekt. Fejl fra modellens server har ingen src.</summary>
public class ErrorEnvelopeDto
{
    public string? Src { get; set; }
}
