using api.Data.Models;
using api.Infrastructure.AiAdapters.Dtos;
using api.Tools;

namespace api.Managers.Conversations;

/// <summary>
/// Holder prompten inden for kontekstvinduet, mens modelløkken arbejder (step 83): et funktionssvar får den plads, der er tilbage, og bliver prompten
/// for stor, gøres de ældste funktionssvar korte, og så fjernes de ældste beskeder i samtalen. Brugerens nyeste besked og systembeskeden fjernes
/// aldrig. Ren hjælper.
/// </summary>
public static class PromptFit
{
    /// <summary>Så kort bliver et ældre funktionssvar, når pladsen er brugt. En liste i JSON beholder noten med tallene for hele listen.</summary>
    public const int ShrunkResultChars = 600;

    /// <summary>Resultatet af Fit: om prompten nu er inden for budgettet, skønnet og hvad der er gjort mindre.</summary>
    public sealed record Outcome(bool Fits, int Tokens, int ShrunkResults, int DroppedMessages);

    /// <summary>
    /// Gør beskederne mindre, til de med funktionerne (toolTokens) er inden for budget: først de ældste funktionssvar (ikke dem fra den seneste runde),
    /// så de ældste beskeder før brugerens nyeste besked (latestUser, indekset i messages), og til sidst den seneste rundes svar ned til
    /// PromptSize.MinResultChars. messages[0] er systembeskeden. Beskederne rettes i listen, og kalderen trækker DroppedMessages fra latestUser.
    /// </summary>
    public static Outcome Fit(List<AiChatMessageDto> messages, int toolTokens, int budget, int latestUser)
    {
        var tokens = PromptSize.EstimateTokens(messages, []) + toolTokens;
        var shrunk = 0;
        var dropped = 0;
        if (tokens <= budget)
        {
            return new Outcome(true, tokens, 0, 0);
        }

        // 1. De ældste funktionssvar. Den seneste rundes svar står efter det sidste kald fra modellen.
        var lastCalls = messages.FindLastIndex(x => x.ToolCalls.Count > 0);
        for (var i = Math.Max(1, latestUser); i < lastCalls && tokens > budget; i++)
        {
            tokens -= Shrink(messages[i], ShrunkResultChars, ref shrunk);
        }

        // 2. De ældste beskeder i samtalen. Samtalen skal stadig begynde med brugeren, så et svar, der står først, fjernes med.
        while (tokens > budget && latestUser > 1)
        {
            tokens -= PromptSize.EstimateMessage(messages[1]);
            messages.RemoveAt(1);
            latestUser--;
            dropped++;
            if (latestUser > 1 && messages[1].Role != ConversationRoles.User)
            {
                tokens -= PromptSize.EstimateMessage(messages[1]);
                messages.RemoveAt(1);
                latestUser--;
                dropped++;
            }
        }

        // 3. Den seneste rundes svar, ned til det mindste, modellen skal have.
        for (var i = Math.Max(lastCalls + 1, latestUser); i < messages.Count && tokens > budget; i++)
        {
            tokens -= Shrink(messages[i], PromptSize.MinResultChars, ref shrunk);
        }

        return new Outcome(tokens <= budget, tokens, shrunk, dropped);
    }

    /// <summary>
    /// Et funktionssvar afkortet til højst maxChars tegn og højst maxTokens tokens (ToolResultText.ForModel). Tal fylder mere end tekst, så længden
    /// rettes efter skønnet, indtil svaret passer, dog aldrig under PromptSize.MinResultChars.
    /// </summary>
    public static string Result(string result, int maxChars, int maxTokens)
    {
        maxChars = Math.Max(PromptSize.MinResultChars, maxChars);
        var text = ToolResultText.ForModel(result, maxChars);
        for (var attempt = 0; attempt < 4 && maxChars > PromptSize.MinResultChars && PromptSize.EstimateText(text) is var tokens && tokens > maxTokens; attempt++)
        {
            maxChars = Math.Max(PromptSize.MinResultChars, (int)(Math.Min(maxChars, text.Length) * (double)maxTokens / tokens * 0.95));
            text = ToolResultText.ForModel(result, maxChars);
        }

        return text;
    }

    /// <summary>Gør et funktionssvar kort og giver, hvor mange tokens det sparede (0 for andre beskeder og svar, der allerede er korte).</summary>
    private static int Shrink(AiChatMessageDto message, int length, ref int shrunk)
    {
        if (message.Role != ConversationRoles.Tool || message.Content.Length <= length)
        {
            return 0;
        }

        var before = PromptSize.EstimateMessage(message);
        message.Content = ToolResultText.ForModel(message.Content, length);
        shrunk++;
        return before - PromptSize.EstimateMessage(message);
    }

    /// <summary>
    /// Brugerens besked, når prompten ikke kan blive lille nok (systembeskeden, funktionerne og den nyeste besked alene er for store). Prompten sendes
    /// ikke: en skåret prompt giver tilfældige svar og kan få serveren til at gå ned (step 82).
    /// </summary>
    public static string TooLargeNote(int contextLength) =>
        $"Jeg kan ikke svare på det her: beskeden fylder sammen med mine instrukser og funktioner mere end sprogmodellens kontekstvindue ({contextLength} tokens), " +
        "og modellen ville miste en del af den. En administrator kan hæve kontekstvinduet for rollen Samtale under Indstillinger → Modelroller, " +
        "eller du kan slå funktioner fra under Indstillinger → Funktioner.";
}
