using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Et groft estimat af, hvor mange tokens en prompt fylder, så appen kan advare, når den er større end modellens kontekstvindue. En server som
/// Ollama beskærer ellers prompten uden at sige det, og modellen mister så værktøjerne, svarene eller spørgsmålet. Ren hjælper.
/// </summary>
public static class PromptSize
{
    /// <summary>
    /// Tegn pr. token. Målt med gemma4:12b-it-qat på testserveren: 35.800 tegn (43 værktøjer, systembesked og spørgsmål) var 8.836 tokens,
    /// altså ca. 4 tegn pr. token.
    /// </summary>
    private const double CharsPerToken = 4;

    /// <summary>Hvert kald og hver besked har lidt ekstra, serveren sætter på (roller og skilletegn).</summary>
    private const int TokensPerMessage = 8;

    /// <summary>Hvert værktøj skrives som JSON med type, funktion og felternes navne, som ikke står i navnet, beskrivelsen og skemaet (ca. 60 tegn).</summary>
    private const int TokensPerTool = 15;

    /// <summary>
    /// Hvor stor en del af kontekstvinduet prompten højst bør fylde. Estimatet er upræcist, og modellen skal have plads til sit svar og til
    /// resultaterne af de værktøjer, den kalder.
    /// </summary>
    public const double MaxShareOfContext = 0.85;

    public static int EstimateTokens(IEnumerable<AiChatMessageDto> messages, IEnumerable<AiToolDefinitionDto> tools)
    {
        double chars = 0;
        var count = 0;
        foreach (var message in messages)
        {
            chars += message.Content.Length;
            foreach (var call in message.ToolCalls)
            {
                chars += call.Name.Length + (call.Arguments.ValueKind == System.Text.Json.JsonValueKind.Undefined ? 0 : call.Arguments.GetRawText().Length);
            }

            count++;
        }

        var toolCount = 0;
        foreach (var tool in tools)
        {
            chars += tool.Name.Length + tool.Description.Length + (tool.ParametersSchema.ValueKind == System.Text.Json.JsonValueKind.Undefined ? 0 : tool.ParametersSchema.GetRawText().Length);
            toolCount++;
        }

        return (int)Math.Ceiling(chars / CharsPerToken) + count * TokensPerMessage + toolCount * TokensPerTool;
    }
}
