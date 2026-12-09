using System.Text.Json;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.ModelRoles.Dtos;
using api.Tools;
using api.Tools.Chart;
using api.Tools.Diagram;

namespace api.Managers.Conversations;

/// <summary>
/// Funktionerne, modellen får med (step 84). Med 64 funktioner fylder definitionerne ca. 13.400 tokens, så med et kontekstvindue på 16384 kan de
/// ikke være der sammen med systembeskeden og arbejdet (step 82). Så vælger ToolSelection dem, der passer til beskeden, inden for budgettet, og
/// modellen får funktionen find_functions, så den selv kan finde resten. Alle funktioner kan stadig kaldes med de samme tilladelser: valget afgør kun,
/// hvilke definitioner der sendes.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Systembeskeden og funktionerne til et svar. Selected er sat, når ikke alle funktioner er med, og modellen har find_functions.</summary>
    private sealed record ToolPlan(string SystemPrompt, List<AiToolDefinitionDto> Definitions, bool Selected);

    /// <summary>Funktionerne til et møde: transskriptionen og referatet er det, et svar i et møde oftest skal bruge.</summary>
    private static readonly string[] MeetingTaskFunctions = ["get_meeting_transcript", "get_meeting_report", "find_meetings"];

    /// <summary>Dokumentopgavernes funktioner (step 64): at finde, læse, gemme og læse op.</summary>
    private static readonly string[] DocumentTaskFunctions =
        ["find_document", "list_folder", "search_documents", "read_file", "create_file", "edit_file", "read_document_aloud"];

    /// <summary>Projektets funktioner i en samtale i et projekt (step 68-71).</summary>
    private static readonly string[] ProjectTaskFunctions = ["get_project", "update_project_brief", "add_project_note"];

    /// <summary>
    /// Vælger funktionerne til et svar. systemPrompt bygger systembeskeden med eller uden sætningen om find_functions. Kender serveren ikke
    /// kontekstvinduet, eller kan alle være der, er alle med (som før step 84). latestText er brugerens nyeste besked med konteksten før den.
    /// </summary>
    private ToolPlan PlanTools(List<AvailableTool> available, IAiServerAdapter adapter, ModelRoleSelectionDto selection, Func<bool, string> systemPrompt,
        string latestText, ToolSelection.Hints hints)
    {
        var definitions = ToolDefinitions(available);
        if (available.Count == 0 || ContextLength(adapter, selection) is not int contextLength || contextLength <= 0)
        {
            return new ToolPlan(systemPrompt(false), definitions, Selected: false);
        }

        // Budgettet regnes med sætningen om find_functions, så det er det samme, om alle er med eller ej (ca. 60 tokens for meget, når de er).
        var budget = PromptSize.Budget(contextLength);
        var withFind = systemPrompt(true);
        var toolBudget = ToolSelection.ToolBudget(budget, PromptSize.EstimateMessageText(withFind), PromptSize.EstimateMessageText(latestText));
        var find = ToolSelection.FindFunctionsDefinition();
        var result = ToolSelection.Select(Candidates(available, definitions), hints, toolBudget, PromptSize.EstimateTool(find));
        if (result.All)
        {
            return new ToolPlan(systemPrompt(false), definitions, Selected: false);
        }

        var byName = definitions.ToDictionary(x => x.Name, StringComparer.Ordinal);
        List<AiToolDefinitionDto> chosen = [.. result.Names.Select(x => byName[x]), find];

        // Kun tal og serverens navn, aldrig beskeden (logging.md).
        logger.LogInformation(
            "Sent {Selected} of {Total} functions and find_functions in a tool budget of {ToolBudget} tokens (context window {ContextLength}): " +
            "{Task} for the task, {Earlier} called before, {Servers} from mentioned servers ({ServerNames}), {Words} from words, {Core} core and {Rest} more",
            result.Names.Count, definitions.Count, toolBudget, contextLength, result.Task, result.Earlier, result.Servers,
            string.Join(", ", result.ServerNames), result.Words, result.Core, result.Rest);
        return new ToolPlan(withFind, chosen, Selected: true);
    }

    /// <summary>
    /// Opgavens funktioner: skriveopgavens (step 71 og 79), dokumentopgavernes (step 64), projektets i en samtale i et projekt og det kald, samtalen
    /// selv laver, når brugeren beder om et projekt (step 68).
    /// </summary>
    private static List<string> TaskFunctions(WriteTask? writeTask, bool documentTask, AiToolCallDto? projectCall, bool inProject, bool chart = false, bool diagram = false)
    {
        List<string> names = [];
        if (writeTask is not null)
        {
            names.Add(writeTask.Function);
            names.AddRange(writeTask.AlsoDone);
            names.AddRange(writeTask.Helpers);
        }

        if (documentTask)
        {
            names.AddRange(DocumentTaskFunctions);
        }

        if (projectCall is not null)
        {
            names.Add(projectCall.Name);
        }

        if (inProject)
        {
            names.AddRange(ProjectTaskFunctions);
        }

        // Step 95: en bøn om et diagram. Tallene hentes med de eksterne funktioner, som ordene fra beskeden og samtalen finder.
        if (chart)
        {
            names.Add(ChartTool.FunctionName);
        }

        // Step 98: en bøn om et procesdiagram. Indholdet kommer fra samtalen, et dokument eller en funktion, som de andre funktioner finder.
        if (diagram)
        {
            names.Add(DiagramTool.FunctionName);
        }

        return names;
    }

    private static List<ToolSelection.Candidate> Candidates(List<AvailableTool> available, List<AiToolDefinitionDto> definitions) =>
        available.Select((x, index) => new ToolSelection.Candidate(x.Function.Name, x.Function.Description ?? string.Empty, x.Tool.Source,
            x.Tool.DisplayName, PromptSize.EstimateTool(definitions[index]))).ToList();

    /// <summary>De funktioner, samtalens tidligere svar har kaldt (ToolCallsJson), så en opfølgning som »Og i går?« har dem med.</summary>
    private static List<string> CalledFunctions(IReadOnlyList<ConversationMessageDto> history)
    {
        var names = new List<string>();
        foreach (var message in history.Where(x => x.Role == ConversationRoles.Assistant && !string.IsNullOrEmpty(x.ToolCallsJson)))
        {
            try
            {
                foreach (var record in JsonSerializer.Deserialize<List<ToolCallRecordDto>>(message.ToolCallsJson!, ToolJson) ?? [])
                {
                    if (!names.Contains(record.Name))
                    {
                        names.Add(record.Name);
                    }
                }
            }
            catch (JsonException)
            {
                // Et kald, der ikke kan læses, giver ingen funktion.
            }
        }

        return names;
    }

    /// <summary>
    /// Kører find_functions (step 84): søger i alle funktioner, brugeren har, og lægger de fundne til definitionerne fra næste runde, så længe de kan
    /// være der. En funktion, der ikke er plads til, kan stadig kaldes med navnet, og svaret har så dens parametre.
    /// </summary>
    private string FindFunctions(AnswerRun run, AiToolCallDto toolCall, ToolCallRecordDto record)
    {
        var query = Query(toolCall.Arguments);
        var definitions = ToolDefinitions(run.Available);
        var candidates = Candidates(run.Available, definitions);
        var found = ToolSelection.Find(candidates, query);
        var sent = run.Definitions.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        var limit = run.Budget is { } budget ? budget - ToolSelection.MinWork(budget) : int.MaxValue;
        var added = 0;
        var functions = new List<object>();
        foreach (var hit in found)
        {
            var definition = definitions[candidates.IndexOf(hit.Candidate)];
            var isSent = sent.Contains(definition.Name);
            if (!isSent && PromptSize.EstimateTokens(run.Messages, [.. run.Definitions, definition]) <= limit)
            {
                run.Definitions.Add(definition);
                sent.Add(definition.Name);
                isSent = true;
                added++;
            }

            functions.Add(new
            {
                name = definition.Name,
                tool = hit.Candidate.ToolDisplayName,
                source = hit.Candidate.Source,
                description = ToolSelection.Short(hit.Candidate.Description),
                parameters = isSent ? (JsonElement?)null : definition.ParametersSchema
            });
        }

        if (added > 0)
        {
            run.ToolTokens = PromptSize.EstimateTools(run.Definitions);
        }

        var servers = candidates.Select(x => x.Source).OfType<string>().Distinct().Order(StringComparer.Ordinal).ToList();
        var message = found.Count == 0
            ? $"Ingen funktioner passer til »{query}«. Prøv et andet ord, også på engelsk" +
              (servers.Count > 0 ? $", eller navnet på en ekstern server: {string.Join(", ", servers)}." : ".")
            : "Kald den funktion, der passer, med det samme. " + (found.Any(x => !sent.Contains(x.Candidate.Name))
                ? "En funktion med parameters er der ikke plads til på listen, men du kan kalde den med navnet og de parametre."
                : "Funktionerne er med fra nu af.");
        var otherTools = run.Available.Where(x => !sent.Contains(x.Function.Name))
            .Select(x => x.Tool.Source is null ? x.Tool.DisplayName : $"{x.Tool.DisplayName} ({x.Tool.Source})")
            .Distinct()
            .Take(40)
            .ToList();

        logger.LogInformation("find_functions found {Found} functions and added {Added} to the functions sent ({Sent} now)", found.Count, added, run.Definitions.Count);
        var result = JsonSerializer.Serialize(new { functions, message, otherTools }, ToolJson);
        record.Ok = true;
        record.Result = Truncate(result, DisplayResultChars);
        return result;
    }

    /// <summary>Søgningen fra find_functions: query, ellers den første tekst i argumenterne (en lille model kan kalde den noget andet).</summary>
    private static string Query(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            return arguments.ValueKind == JsonValueKind.String ? arguments.GetString() ?? string.Empty : string.Empty;
        }

        if (arguments.TryGetProperty("query", out var query) && query.ValueKind == JsonValueKind.String)
        {
            return query.GetString() ?? string.Empty;
        }

        return arguments.EnumerateObject().Select(x => x.Value).FirstOrDefault(x => x.ValueKind == JsonValueKind.String) is { ValueKind: JsonValueKind.String } text
            ? text.GetString() ?? string.Empty
            : string.Empty;
    }
}
