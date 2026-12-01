using Microsoft.Extensions.AI;

namespace api.Tools;

/// <summary>
/// Det, et værktøj kaldes for: brugeren og samtalen, eller mødet, når assistenten svarer i et møde (step 15, ConversationId er så
/// Guid.Empty). Samtale-manageren lægger det i AIFunctionArguments.Context, så værktøjer aldrig tager brugerens id fra modellens
/// argumenter (tools.md regel 4).
/// </summary>
public sealed record ToolContext(Guid UserId, Guid ConversationId, bool HasExternalContent, Guid? MeetingId = null)
{
    public static ToolContext From(AIFunctionArguments arguments) =>
        arguments.Context is not null && arguments.Context.TryGetValue(typeof(ToolContext), out var value) && value is ToolContext context
            ? context
            : throw new InvalidOperationException("Værktøjet blev kaldt uden ToolContext.");
}
