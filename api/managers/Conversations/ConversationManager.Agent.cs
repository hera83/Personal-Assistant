using System.Diagnostics;
using System.Text;
using System.Text.Json;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Tools.Diagram;

namespace api.Managers.Conversations;

/// <summary>
/// Agenten (step 40): før et svar vurderer modellen selv, om den skal svare, spørge eller arbejde (AgentAssessment), og en afslutning som "tak" er en
/// regel (SmallTalk). Selve svaret er derefter som før: en runde uden værktøjer streames, og arbejdet med værktøjer er stille (step 39).
/// </summary>
public partial class ConversationManager
{
    /// <summary>
    /// Ruten for en besked og det, den kræver af svaret. Answer svarer uden værktøjer (NoTools), Ask er spørgsmålet (også det faste svar på en
    /// afslutning), og Work arbejder med værktøjer. ExpectsCall er kun sat, når en vurdering faktisk sagde work, eller når beskeden er en
    /// dokumentopgave (step 64), og ikke når vurderingen ikke kunne læses (fail-open).
    /// </summary>
    private sealed record AgentPlan(AgentRoute Route, string Question, bool ExpectsCall);

    /// <summary>
    /// Afgør ruten for den nyeste besked (step 40). Fejl fra serveren går videre som i det almindelige svar. Alt andet, der går galt (timeout, et svar,
    /// der ikke kan læses, eller et værktøjskald i stedet for JSON), giver Work: det assistenten gjorde før.
    /// </summary>
    private async Task<AgentPlan> PlanAsync(AnswerRun run, string text, IReadOnlyList<ConversationMessageDto> history, Guid userMessageId,
        AgentSettings agent, bool isTask, CancellationToken cancellationToken)
    {
        if (!agent.Enabled)
        {
            return new AgentPlan(AgentRoute.Work, string.Empty, ExpectsCall: false);
        }

        if (SmallTalk.IsClosing(text, PreviousAssistantText(history, userMessageId)))
        {
            return new AgentPlan(AgentRoute.Ask, SmallTalk.Reply(text, Random.Shared.Next()), ExpectsCall: false);
        }

        // Uden værktøjer er der kun at svare.
        if (run.Available.Count == 0)
        {
            return new AgentPlan(AgentRoute.Answer, string.Empty, ExpectsCall: false);
        }

        // En dokumentopgave (step 64) er altid arbejde: vurderingen fik modellen til at spørge, hvor et dokument lå, hvad det hed, og hvad den selv
        // skulle skrive. Ingen vurdering sparer også et kald (ca. 1,3 s), og skubbet kommer, hvis modellen ikke kalder en funktion.
        // Det samme gælder en opgave om at skrive i projektbeskrivelsen eller tilføje en note i projektet (step 71) og om at gemme på en person (step 79).
        if (isTask)
        {
            logger.LogInformation("Skipped the assessment: the message is a document task or asks to write in the project, on a person or a reminder, so the model works");
            return new AgentPlan(AgentRoute.Work, string.Empty, ExpectsCall: true);
        }

        // En opfølgning om en anden periode, dag eller person, efter et svar, der hentede data med en funktion, er arbejde (step 86): vurderingen sagde
        // answer, og svaret uden funktioner opdigtede tallene eller sagde, at assistenten ikke havde dem.
        if (AgentAssessment.AsksForOtherPeriodOrPerson(text) && PreviousAnswerUsedTools(history, userMessageId))
        {
            logger.LogInformation("Skipped the assessment: the message asks for another period or person after an answer that used tools, so the model works");
            return new AgentPlan(AgentRoute.Work, string.Empty, ExpectsCall: true);
        }

        var result = await AssessAsync(run, agent, cancellationToken);
        return new AgentPlan(result.Route, result.Question, ExpectsCall: result.Understood);
    }

    /// <summary>Om assistentens svar lige før brugerens nyeste besked har kaldt en funktion, der lykkedes (ikke find_functions), step 86.</summary>
    private static bool PreviousAnswerUsedTools(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId)
    {
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0; i--)
        {
            if (history[i].Role != ConversationRoles.Assistant || history[i].Status == ConversationMessageStatus.Streaming)
            {
                continue;
            }

            if (string.IsNullOrEmpty(history[i].ToolCallsJson))
            {
                return false;
            }

            try
            {
                return (JsonSerializer.Deserialize<List<ToolCallRecordDto>>(history[i].ToolCallsJson!, ToolJson) ?? [])
                    .Any(x => x.Ok && x.Name != ToolSelection.FindFunctionsName);
            }
            catch (JsonException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Om assistentens svar lige før brugerens nyeste besked viste et procesdiagram (show_diagram, der lykkedes), step 100: så kan »Ret det …« være en rettelse.</summary>
    private static bool PreviousAnswerShowedDiagram(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId)
    {
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0; i--)
        {
            if (history[i].Role != ConversationRoles.Assistant || history[i].Status == ConversationMessageStatus.Streaming)
            {
                continue;
            }

            if (string.IsNullOrEmpty(history[i].ToolCallsJson))
            {
                return false;
            }

            try
            {
                return (JsonSerializer.Deserialize<List<ToolCallRecordDto>>(history[i].ToolCallsJson!, ToolJson) ?? [])
                    .Any(x => x.Ok && x.Name == DiagramTool.FunctionName);
            }
            catch (JsonException)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Det skjulte vurderingskald: samtalen og de samme værktøjer som til svaret (serveren genbruger begyndelsen af prompten) og instruktionen lagt til
    /// brugerens nyeste besked i en kopi, så den aldrig gemmes og aldrig står i svarets kald.
    /// </summary>
    private async Task<AgentAssessment.Result> AssessAsync(AnswerRun run, AgentSettings agent, CancellationToken cancellationToken)
    {
        var messages = run.Messages.Select(x => new AiChatMessageDto
        {
            Role = x.Role,
            Content = x.Content,
            Attachments = x.Attachments,
            ToolCalls = x.ToolCalls,
            ToolCallId = x.ToolCallId,
            ToolName = x.ToolName
        }).ToList();
        AddHiddenInstruction(messages, AgentAssessment.Instruction);

        // Er der ikke plads til vurderingen med funktionerne (step 83), arbejder modellen, som den gjorde før vurderingen. En vurdering uden
        // funktionerne ville ikke vide, hvad assistenten kan. Funktionerne er de samme som svarets (de valgte, når ikke alle kan være der, step 84),
        // så serveren kan genbruge begyndelsen af prompten.
        PrepareBudget(run);
        var tools = run.Definitions;
        if (!HiddenCallFits(run, messages, tools, AgentAssessment.Schema, agent.AssessMaxTokens))
        {
            logger.LogInformation("The assessment is skipped: with {Tools} tools it does not fit in the context window, so the model works", tools.Count);
            return AgentAssessment.Fallback;
        }

        var request = new AiChatRequestDto
        {
            Model = run.Selection.ModelName,
            Messages = messages,
            ContextLength = ContextLength(run.Adapter, run.Selection),
            KeepAlive = KeepAlive(run.Adapter, run.Selection),
            Think = run.Thinking ? false : null,
            Temperature = 0,
            MaxTokens = agent.AssessMaxTokens,
            ResponseSchema = AgentAssessment.Schema,
            Tools = tools
        };

        var stopwatch = Stopwatch.StartNew();
        var text = new StringBuilder();
        var calledTool = false;
        AiChatChunkDto? last = null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(agent.AssessTimeout);
        try
        {
            await foreach (var chunk in run.Adapter.ChatStreamAsync(Connection(run.Selection), request, timeout.Token))
            {
                if (!string.IsNullOrEmpty(chunk.Content))
                {
                    text.Append(chunk.Content);
                }

                calledTool |= chunk.ToolCalls is { Count: > 0 };
                last = chunk.Done ? chunk : last;
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The assessment did not answer within {Seconds} seconds, so the model works (Agent:AssessTimeoutSeconds)", agent.AssessTimeout.TotalSeconds);
            return AgentAssessment.Fallback;
        }
        catch (AiServerException ex)
        {
            // Vurderingen må aldrig vælte svaret (step 87): fejler serveren, arbejder modellen, som den gjorde før vurderingen, og selve svaret har
            // sine egne nye forsøg. En fejl, der ikke går over (fx en model, der ikke findes), kommer igen i svaret med den rigtige besked.
            logger.LogWarning("The assessment failed on the AI server ({StatusCode}: {Error}), so the model works", (int)ex.StatusCode, ex.Message);
            return AgentAssessment.Fallback;
        }

        // En server, der ikke kan tvinge JSON, kan finde på at kalde et værktøj i stedet. Så er opgaven arbejde.
        var result = calledTool ? AgentAssessment.Fallback : AgentAssessment.Parse(text.ToString());

        // Kun tal, aldrig tekst (logging.md): hvor meget af prompten serveren evaluerede (et lavt tal er en genbrugt prompt, step 24) og hvor meget modellen skrev.
        logger.LogInformation("Assessed the message as {Route} in {DurationMs} ms ({Understood}): {PromptTokens} prompt tokens evaluated, {CompletionTokens} written",
            result.Route, stopwatch.ElapsedMilliseconds, result.Understood ? "understood" : "not understood, so the model works", last?.PromptTokens, last?.CompletionTokens);
        return result;
    }

    /// <summary>
    /// Et svar uden værktøjer (answer og afslutninger) har en anden begyndelse af prompten end vurderingen og de andre svar, og serveren genbruger kun
    /// begyndelsen af den sidste prompt: målt på testserveren tog næste vurdering 5-7 s i stedet for 1 s (ca. 8.000 tokens med værktøjerne). Derfor
    /// sendes systembeskeden med værktøjerne igen i baggrunden (som opvarmningen, step 24), mens brugeren læser svaret. Fejl og timeout ignoreres.
    /// Slået fra med Conversations:PrimeOnWarmUp = false.
    /// </summary>
    private void PrimeToolsInBackground(AnswerRun run)
    {
        if (run.Available.Count == 0 || !configuration.GetValue("Conversations:PrimeOnWarmUp", true))
        {
            return;
        }

        var request = new AiChatRequestDto
        {
            Model = run.Selection.ModelName,
            Messages =
            [
                new AiChatMessageDto { Role = ConversationRoles.System, Content = run.Messages[0].Content },
                new AiChatMessageDto { Role = ConversationRoles.User, Content = "Hej" }
            ],
            ContextLength = ContextLength(run.Adapter, run.Selection),
            KeepAlive = KeepAlive(run.Adapter, run.Selection),
            Think = run.Thinking ? false : null,
            Tools = run.SelectedDefinitions ?? ToolDefinitions(run.Available),
            MaxTokens = 1
        };
        var adapter = run.Adapter;
        var connection = Connection(run.Selection);
        var log = logger;
        _ = Task.Run(async () =>
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                await foreach (var _ in adapter.ChatStreamAsync(connection, request, timeout.Token))
                {
                }
            }
            catch (Exception ex) when (ex is AiServerException or OperationCanceledException)
            {
                log.LogDebug(ex, "Priming the prompt with the tools after an answer without tools failed");
            }
        });
    }

    /// <summary>Assistentens svar lige før brugerens nyeste besked (til SmallTalk), eller null.</summary>
    private static string? PreviousAssistantText(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId)
    {
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0; i--)
        {
            if (history[i].Role == ConversationRoles.Assistant && history[i].Status != ConversationMessageStatus.Streaming && !string.IsNullOrWhiteSpace(history[i].Content))
            {
                return history[i].Content;
            }
        }

        return null;
    }
}
