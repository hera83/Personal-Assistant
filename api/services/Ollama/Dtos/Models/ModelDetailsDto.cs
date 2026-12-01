namespace api.Services.Ollama.Dtos.Models;

/// <summary>Feltet details i /api/tags, /api/show og /api/ps.</summary>
public class ModelDetailsDto
{
    public string? Family { get; set; }
    public string? ParameterSize { get; set; }
    public string? QuantizationLevel { get; set; }

    /// <summary>Den største kontekst i tokens. Kun i /api/tags fra Ollama 0.40 (i /api/show står den i model_info).</summary>
    public int? ContextLength { get; set; }
}
