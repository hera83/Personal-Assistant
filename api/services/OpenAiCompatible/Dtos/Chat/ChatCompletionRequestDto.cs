namespace api.Services.OpenAiCompatible.Dtos.Chat;

/// <summary>POST /v1/chat/completions.</summary>
public class ChatCompletionRequestDto
{
    public string Model { get; set; } = string.Empty;
    public List<ChatCompletionMessageDto> Messages { get; set; } = [];
    public bool Stream { get; set; } = true;
    public StreamOptionsDto? StreamOptions { get; set; }
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }

    /// <summary>Værktøjer, modellen må kalde. null, når der ingen er.</summary>
    public List<ChatToolDto>? Tools { get; set; }

    /// <summary>OpenAI's reasoning_effort, fx "none" for at slå tænkning fra (LM Studio). Kun servertyper, der kender værdien, sætter den.</summary>
    public string? ReasoningEffort { get; set; }

    /// <summary>
    /// Udvidelse i vLLM, SGLang og llama.cpp: variabler til modellens chat-skabelon, fx {"enable_thinking": false}.
    /// Kun servertyper, der kender feltet, sætter det. null sendes ikke.
    /// </summary>
    public Dictionary<string, object>? ChatTemplateKwargs { get; set; }

    /// <summary>Udvidelse i TextGen og Xinference: false slår tænkning fra. Kun servertyper, der kender feltet, sætter det. null sendes ikke.</summary>
    public bool? EnableThinking { get; set; }
}
