using System.ComponentModel;
using System.Text.Json;
using api.Managers.Memories;
using api.Managers.Memories.Dtos;
using api.Managers.Memories.Interfaces;
using Microsoft.Extensions.AI;
using ToolRememberResultDto = api.Tools.Remembering.Dtos.RememberResultDto;

namespace api.Tools.Remembering;

/// <summary>
/// Husk (step 13): gemmer det, brugeren beder assistenten huske, i brugerens hukommelse. Har samtalen fået indhold udefra, bliver det
/// kun et forslag, som brugeren skal godkende under Hukommelse, så en mail eller en webside ikke kan plante falske minder. Ændrer
/// brugerens data, så Effect er Change (tools.md regel 1). Slået fra sammen med Læring og hukommelse.
/// </summary>
public class RememberTool(IMemoryManager memory) : ITool
{
    private IReadOnlyList<AIFunction>? _functions;

    /// <summary>Navnet, brugeren ser. Systembeskeden bruger det i reglen om at gemme det, brugeren beder om.</summary>
    public const string Title = "Husk";

    public const string ToolName = "memory_remember";

    /// <summary>Funktionen til modellen.</summary>
    public const string FunctionName = "remember";

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Gemmer det, du beder assistenten huske, i din hukommelse, så det bruges i senere samtaler. Har samtalen fået indhold " +
                                 "udefra, fx en mail eller en webside, bliver det et forslag, som du skal godkende under Hukommelse.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(RememberAsync, FunctionName,
            "Saves something the user explicitly asks you to remember, so you know it in later conversations. Only use it when the user asks you to " +
            "remember something. Write the memory as one short Danish sentence addressed to the user, e.g. 'Du foretrækker korte svar.' or " +
            "'Du drikker kaffe uden mælk.' Facts about a specific person belong in the person register (add_person_fact), not here. " +
            "NEVER use it for a reminder (\"husk mig på\", \"mind mig om\", \"påmind mig\", or anything the user wants to be told at a time): " +
            "that is create_reminder, which sends a notification and a push at the time.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String
            ? $"Husk: {MemoryPrompts.Clean(text.GetString())}"
            : null;

    private async Task<ToolRememberResultDto> RememberAsync(
        [Description("What to remember: one short Danish sentence addressed to the user.")] string text,
        AIFunctionArguments arguments,
        [Description("People, Projects, Preferences or Other.")] string category = "Other",
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        // I et møde (step 15) er kilden mødet og ikke en samtale.
        var result = await memory.RememberAsync(context.UserId, context.MeetingId is null ? context.ConversationId : null, context.HasExternalContent,
            MemoryPrompts.ParseCategory(category),
            text, cancellationToken);
        var message = result.Outcome switch
        {
            RememberOutcome.Saved => "Gemt. Du husker det fra nu af, også i nye samtaler.",
            RememberOutcome.Suggested => "Gemt som forslag, fordi samtalen har indhold udefra. Brugeren skal godkende det under Hukommelse, før du bruger det.",
            RememberOutcome.AlreadyKnown => "Det husker du allerede.",
            RememberOutcome.AlreadySuggested => "Det er allerede foreslået og venter på, at brugeren godkender det under Hukommelse.",
            RememberOutcome.Disabled => throw new ToolException(
                "Læring og hukommelse er slået fra under Indstillinger → Privatliv og data, så du kan ikke huske noget. Sig det til brugeren."),
            RememberOutcome.Empty => throw new ToolException("Skriv, hvad der skal huskes."),
            _ => throw new ToolException($"Skriv det kortere, højst {MemoryPrompts.MaxTextLength} tegn.")
        };

        return new ToolRememberResultDto
        {
            Status = result.Outcome switch
            {
                RememberOutcome.Saved => "saved",
                RememberOutcome.Suggested => "suggested",
                RememberOutcome.AlreadyKnown => "already_known",
                _ => "already_suggested"
            },
            Category = MemoryPrompts.CategoryName(result.Item?.Category ?? MemoryPrompts.ParseCategory(category)),
            Text = result.Item?.Text ?? MemoryPrompts.Clean(text),
            Message = message
        };
    }
}
