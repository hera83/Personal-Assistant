using System.Text.Json;
using api.Infrastructure.AiAdapters.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Et skøn over, hvor mange tokens en prompt fylder, og hvor meget plads der er i modellens kontekstvindue (step 83). En server som Ollama skærer en
/// prompt, der er større end kontekstvinduet, uden at sige det, og modellen mister så sine instrukser, funktionerne og spørgsmålet (step 82: med 64
/// funktioner og 16.384 tokens svarede modellen »Hej! Jeg er klar til at hjælpe dig …« på et spørgsmål om blodsukkeret, og serveren gik ned).
/// Appen kender ikke modellens tokenizer, så skønnet er afstemt med Ollamas tal og ligger lidt over dem (se konstanterne). Ren hjælper.
/// </summary>
public static class PromptSize
{
    // Afstemt med Ollamas prompt_eval_count på testserveren med gemma4:e4b-it-qat (step 83, kun opdigtede data). Tekst og funktioner tælles i tre
    // slags tegn: bogstaver og mellemrum, cifre og andre tegn (tegnsætning og JSON's { } " : ,).
    //   systembeskeden (11.681 tegn, dansk og Markdown): 3.487 tokens, skøn 3.554 (+2 %)
    //   dansk tekst (3.060 tegn): 827 tokens, skøn 892 (+8 %)
    //   en liste med 120 målinger i JSON (8.679 tegn, 1.969 cifre): 4.402 tokens, skøn 4.485 (+2 %), ca. 2 tegn pr. token
    //   de 64 funktioner (49.975 tegn i navne, beskrivelser og skemaer): 13.410 tokens, skøn 13.916 (+4 %)
    // Den gamle regel (4 tegn pr. token) gav 12.494 for listen med målinger, altså under det halve.

    /// <summary>Bogstaver og mellemrum pr. token i beskederne.</summary>
    private const double LettersPerToken = 3.5;

    /// <summary>Andre tegn pr. token i beskederne. Tegnsætning og JSON's skilletegn er ofte et token hver.</summary>
    private const double SymbolsPerToken = 2;

    /// <summary>
    /// Tokens pr. ciffer. Gemma og Qwen giver hvert ciffer sit eget token, så tal, tidspunkter og id'er fylder meget mere end tekst. Andre tokenizere
    /// samler cifre, og så ligger skønnet over.
    /// </summary>
    private const double TokensPerDigit = 1;

    /// <summary>Bogstaver og mellemrum pr. token i funktionernes definitioner. Serverens skabelon skriver dem mere kompakt end beskeder.</summary>
    private const double ToolLettersPerToken = 4;

    /// <summary>Andre tegn pr. token i funktionernes definitioner.</summary>
    private const double ToolSymbolsPerToken = 2.5;

    /// <summary>Hver besked har lidt ekstra, serveren sætter på (rollen og skilletegn i modellens skabelon).</summary>
    private const int TokensPerMessage = 8;

    /// <summary>Hver funktion har lidt ekstra i serverens skabelon.</summary>
    private const int TokensPerTool = 4;

    /// <summary>Et funktionssvar er altid mindst så langt (step 83), så modellen får noget at arbejde med, også når pladsen er brugt.</summary>
    public const int MinResultChars = 1000;

    /// <summary>
    /// Hvor mange tokens prompten højst må fylde: kontekstvinduet minus reserven til svaret (ConversationPromptBuilder.ReplyReserve). Reserven tager også
    /// den lille fejl i skønnet og de skjulte instrukser (vurderingen og skubbene).
    /// </summary>
    public static int Budget(int contextLength) => Math.Max(0, contextLength - ConversationPromptBuilder.ReplyReserve(contextLength));

    /// <summary>Tokens i en tekst i en besked: bogstaverne, cifrene og de andre tegn hver for sig.</summary>
    public static int EstimateText(string? text) => Estimate(text, LettersPerToken, SymbolsPerToken);

    /// <summary>Tokens i en besked med teksten alene.</summary>
    public static int EstimateMessageText(string? text) => EstimateText(text) + TokensPerMessage;

    /// <summary>Tokens i én besked: teksten, kaldene (navn og argumenter) og det, serveren sætter på.</summary>
    public static int EstimateMessage(AiChatMessageDto message)
    {
        var tokens = EstimateText(message.Content) + TokensPerMessage;
        foreach (var call in message.ToolCalls)
        {
            tokens += EstimateText(call.Name) + (call.Arguments.ValueKind == JsonValueKind.Undefined ? 0 : EstimateText(call.Arguments.GetRawText()));
        }

        return tokens;
    }

    /// <summary>Tokens i funktionernes definitioner.</summary>
    public static int EstimateTools(IEnumerable<AiToolDefinitionDto> tools) => tools.Sum(EstimateTool);

    /// <summary>Tokens i én funktions definition: navnet, beskrivelsen, skemaet og det, serveren sætter på.</summary>
    public static int EstimateTool(AiToolDefinitionDto tool) =>
        Estimate(tool.Name, ToolLettersPerToken, ToolSymbolsPerToken) + Estimate(tool.Description, ToolLettersPerToken, ToolSymbolsPerToken) +
        (tool.ParametersSchema.ValueKind == JsonValueKind.Undefined ? 0 : Estimate(tool.ParametersSchema.GetRawText(), ToolLettersPerToken, ToolSymbolsPerToken)) +
        TokensPerTool;

    public static int EstimateTokens(IEnumerable<AiChatMessageDto> messages, IEnumerable<AiToolDefinitionDto> tools) =>
        messages.Sum(EstimateMessage) + EstimateTools(tools);

    private static int Estimate(string? text, double lettersPerToken, double symbolsPerToken)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var letters = 0;
        var digits = 0;
        foreach (var c in text)
        {
            if (char.IsAsciiDigit(c))
            {
                digits++;
            }
            else if (char.IsLetter(c) || char.IsWhiteSpace(c))
            {
                letters++;
            }
        }

        return (int)Math.Ceiling(letters / lettersPerToken + digits * TokensPerDigit + (text.Length - letters - digits) / symbolsPerToken);
    }
}
