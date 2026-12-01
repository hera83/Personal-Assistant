namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Et stykke af et streamet svar. Det sidste har Done = true og evt. tal for tokens og tider.</summary>
public class AiChatChunkDto
{
    public string? Content { get; set; }
    public bool Done { get; set; }
    public string? DoneReason { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public double? LoadSeconds { get; set; }
    public double? TotalSeconds { get; set; }

    /// <summary>Tiden, svaret blev genereret i (uden indlæsning og prompt), til tokens pr. sekund.</summary>
    public double? EvalSeconds { get; set; }

    /// <summary>Værktøjskald, modellen vil have udført. Kun hele kald: adapteren samler kald, der streames i stykker.</summary>
    public List<AiToolCallDto>? ToolCalls { get; set; }
}
