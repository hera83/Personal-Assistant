namespace api.Infrastructure.AiAdapters.Dtos;

public class AiChatRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<AiChatMessageDto> Messages { get; set; } = [];
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }

    /// <summary>Kontekstvinduet i tokens (Ollama: num_ctx).</summary>
    public int? ContextLength { get; set; }

    /// <summary>Hvor længe modellen bliver i VRAM efter kaldet (Ollama: keep_alive, fx "30m" eller "-1").</summary>
    public string? KeepAlive { get; set; }

    /// <summary>Tænkning til modeller, der kan det (Ollama: think). null = serverens standard.</summary>
    public bool? Think { get; set; }

    /// <summary>Værktøjer, modellen må kalde (kapabiliteten Tools). Tom liste = ingen værktøjer.</summary>
    public List<AiToolDefinitionDto> Tools { get; set; } = [];
}
