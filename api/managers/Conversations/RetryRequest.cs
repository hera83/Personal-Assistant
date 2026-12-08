using System.Text.RegularExpressions;
using api.Data.Models;
using api.Repositories.Conversations.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// "Prøv igen" efter et svar, der fejlede (step 89). Når sprogmodellens server fejler (en delt server, der stopper modellen), skriver eller siger brugeren
/// "prøv igen". Uden denne regel blev "prøv igen" læst som en ny opgave: personerne, dokumenterne, projektet og vurderingen blev fundet ud fra ordene
/// "prøv igen", og assistenten mistede opgaven. Med reglen gentager svaret den oprindelige besked. Ren hjælper uden afhængigheder.
/// </summary>
public static partial class RetryRequest
{
    /// <summary>En gentagelse har højst så mange ord. En længere besked er en ny opgave.</summary>
    public const int MaxWords = 8;

    // Udsagnsord, der sammen med "igen" eller "en gang til" betyder at prøve igen: "prøv igen", "kan du prøve en gang til?", "gør det igen".
    private static readonly HashSet<string> Verbs = ["prøv", "prøve", "forsøg", "forsøge", "kør", "køre", "gør", "gøre", "try"];

    // Ord, der alene betyder at gentage: "gentag", "retry".
    private static readonly HashSet<string> RepeatWords = ["gentag", "gentage", "retry"];

    // Det, der gør et udsagnsord til en gentagelse: "igen", "again", "en gang til", "en gang mere", "one more time".
    private static readonly HashSet<string> Again = ["igen", "again"];

    // Høflighed og fyldord, som må stå i en gentagelse. Alle andre ord gør beskeden til en ny opgave ("prøv igen med Line").
    private static readonly HashSet<string> Fillers =
    [
        "kan", "kunne", "vil", "du", "ikke", "lige", "venligst", "bare", "så", "nu", "ja", "jamen", "jo", "tak", "ok", "okay", "hej", "gerne", "godt", "det",
        "den", "en", "gang", "til", "mere", "please", "can", "could", "you", "just", "it", "one", "more", "time", "pls"
    ];

    // Uden et udsagnsord er "igen" og "en gang til" kun en gentagelse med disse ord omkring, så "tak igen" er en afslutning og ikke en gentagelse.
    private static readonly HashSet<string> BareFillers = ["kan", "du", "ikke", "lige", "så", "bare", "please", "ja", "jamen", "nu", "ok", "okay", "en", "gang", "til", "mere"];

    /// <summary>
    /// Er hele beskeden en bøn om at prøve igen? Korte beskeder som "prøv igen", "prøv lige igen", "igen", "en gang til", "kan du prøve igen?", "gør det
    /// igen", "gentag" og "try again". Højst MaxWords ord, og kun ord om at prøve igen og høflighed: "prøv igen med en anden farve" er en ny opgave.
    /// </summary>
    public static bool IsRetry(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var words = Word().Matches(text.ToLowerInvariant()).Select(x => x.Value).ToList();
        if (words.Count == 0 || words.Count > MaxWords)
        {
            return false;
        }

        if (words.Any(x => !Verbs.Contains(x) && !RepeatWords.Contains(x) && !Again.Contains(x) && !Fillers.Contains(x)))
        {
            return false;
        }

        if (words.Any(RepeatWords.Contains))
        {
            return true;
        }

        var again = words.Any(Again.Contains) || HasOnceMore(words);
        if (!again)
        {
            return false;
        }

        return words.Any(Verbs.Contains) || words.All(x => Again.Contains(x) || BareFillers.Contains(x));
    }

    /// <summary>
    /// Brugerens oprindelige besked, når beskeden userMessageId er en gentagelse (IsRetry), og svaret på den oprindelige besked er fejlet, stoppet eller
    /// aldrig blev færdigt (også efter flere fejl og gentagelser i træk). Ellers null: efter et svar, der lykkedes, er "prøv igen" en almindelig besked,
    /// som modellen selv forstår ud fra samtalen ("lav det om").
    /// </summary>
    public static ConversationMessageDto? Find(IReadOnlyList<ConversationMessageDto> messages, Guid userMessageId)
    {
        var index = -1;
        for (var i = 0; i < messages.Count; i++)
        {
            if (messages[i].Id == userMessageId)
            {
                index = i;
                break;
            }
        }

        if (index < 0 || messages[index].Role != ConversationRoles.User || !IsRetry(messages[index].Content))
        {
            return null;
        }

        for (var i = index - 1; i >= 0; i--)
        {
            var message = messages[i];
            if (message.Role == ConversationRoles.Assistant)
            {
                // Et svar, der lykkedes, afslutter opgaven. Fejlet, stoppet og et svar, der aldrig blev færdigt (en genstart), gør ikke.
                if (message.Status == ConversationMessageStatus.Complete)
                {
                    return null;
                }

                continue;
            }

            if (message.Role != ConversationRoles.User)
            {
                continue;
            }

            if (!IsRetry(message.Content))
            {
                return message;
            }
        }

        return null;
    }

    /// <summary>Samtalen til og med beskeden messageId: prompten ender med den oprindelige besked, når "prøv igen" gentager den.</summary>
    public static List<ConversationMessageDto> Through(IReadOnlyList<ConversationMessageDto> messages, Guid messageId)
    {
        var result = new List<ConversationMessageDto>();
        foreach (var message in messages)
        {
            result.Add(message);
            if (message.Id == messageId)
            {
                break;
            }
        }

        return result;
    }

    private static bool HasOnceMore(List<string> words)
    {
        for (var i = 0; i + 1 < words.Count; i++)
        {
            if ((words[i] == "gang" && words[i + 1] is "til" or "mere") || (words[i] == "more" && words[i + 1] == "time"))
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
