using System.Text.Json;
using Microsoft.Extensions.AI;

namespace api.Tools;

/// <summary>
/// Det, et værktøj kaldes for: brugeren og samtalen, eller mødet, når assistenten svarer i et møde (step 15, ConversationId er så
/// Guid.Empty). Samtale-manageren lægger det i AIFunctionArguments.Context, så værktøjer aldrig tager brugerens id fra modellens
/// argumenter (tools.md regel 4).
/// </summary>
public sealed record ToolContext(Guid UserId, Guid ConversationId, bool HasExternalContent, Guid? MeetingId = null)
{
    /// <summary>
    /// Det, værktøjet vil have vist i chatten ud over svaret til modellen (step 95 og 98: et diagram, JSON med en <c>type</c>). Værktøjet sætter det, og
    /// samtalen gemmer det på kaldet og sender det med resultatet, så brugeren ser det. Modellen får det aldrig at se, så det fylder intet i prompten.
    /// </summary>
    public JsonElement? Display { get; set; }

    /// <summary>
    /// Giver hele resultatet af det seneste kald af en funktion i det samme svar, eller null, når den ikke er kaldt, eller kaldet fejlede (step 95).
    /// Så et værktøj kan bruge tallene fra et andet kald uden, at modellen skriver dem af: modellen ser kun et afkortet resultat (step 83).
    /// </summary>
    public Func<string, string?>? EarlierResult { get; init; }

    /// <summary>
    /// Den slags diagram, brugeren bad om med sine egne ord (»punktdiagram«, »søjlediagram«, »linjediagram«), eller null (step 97). Den lille model
    /// glemmer ofte at skrive type, og så er det brugerens ord, der gælder, og ikke linjen, som er standard.
    /// </summary>
    public string? ChartKind { get; init; }

    public static ToolContext From(AIFunctionArguments arguments) =>
        arguments.Context is not null && arguments.Context.TryGetValue(typeof(ToolContext), out var value) && value is ToolContext context
            ? context
            : throw new InvalidOperationException("Værktøjet blev kaldt uden ToolContext.");
}
