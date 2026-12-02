using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.ModelRoles.Dtos;

namespace api.Managers.Conversations;

/// <summary>
/// Modelløkken, som både et svar i en samtale (ConversationManager.Send.cs) og et svar i et møde (ConversationManager.Meetings.cs) bruger:
/// modellen svarer eller kalder værktøjer, indtil den svarer uden kald (tools.md regel 12-13). Kalderen gemmer svaret og sender Done.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Det, der skal til for ét svar, og det, løkken samler undervejs. Status er Failed, indtil løkken slutter pænt.</summary>
    private sealed class AnswerRun(ModelRoleSelectionDto selection, IAiServerAdapter adapter, bool thinking, List<AvailableTool> available,
        ToolCallState call, List<AiChatMessageDto> messages, Guid answerId)
    {
        public ModelRoleSelectionDto Selection { get; } = selection;
        public IAiServerAdapter Adapter { get; } = adapter;
        public bool Thinking { get; } = thinking;
        public List<AvailableTool> Available { get; } = available;
        public ToolCallState Call { get; } = call;
        public List<AiChatMessageDto> Messages { get; } = messages;
        public Guid AnswerId { get; } = answerId;

        public StringBuilder Content { get; } = new();
        public List<ToolCallRecordDto> Records { get; } = [];
        public ConversationMessageStatus Status { get; set; } = ConversationMessageStatus.Failed;
        public int? PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public Stopwatch Stopwatch { get; } = Stopwatch.StartNew();
    }

    /// <summary>Værktøjernes definitioner til modellen. PrimeAsync bruger de samme, så serveren kan genbruge begyndelsen af prompten.</summary>
    private static List<AiToolDefinitionDto> ToolDefinitions(List<AvailableTool> available) => available.Select(x => new AiToolDefinitionDto
    {
        Name = x.Function.Name,
        Description = x.Function.Description,
        ParametersSchema = x.Function.JsonSchema
    }).ToList();

    /// <summary>
    /// Streamer svaret som Delta, ToolCall og ToolResult. Stop er et forventet udfald (Cancelled). Fejl fra serveren går videre til
    /// kalderen, som gemmer svaret med status Failed.
    /// </summary>
    private async IAsyncEnumerable<ConversationEventDto> RunModelAsync(AnswerRun run, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var settings = run.Call.Settings;
        var definitions = ToolDefinitions(run.Available);
        var messages = run.Messages;

        var contextLength = ContextLength(run.Adapter, run.Selection);
        var warnedAboutContext = false;

        // Tilsynet (step 35): holder modellen op uden at have svaret, får den et skjult skub, højst MaxNudgesPerAnswer gange pr. svar.
        var offered = run.Available.Select(x => new ToolRoundGuard.Offered(x.Function.Name, x.Tool.DisplayName)).ToList();
        var nudges = 0;

        // Når loftet er nået, får modellen ingen værktøjer og skal svare med det, den har. Et skub koster en runde, men ikke et kald.
        for (var round = 0; round <= settings.MaxCallsPerAnswer + settings.MaxNudgesPerAnswer; round++)
        {
            var offerTools = definitions.Count > 0 && run.Records.Count < settings.MaxCallsPerAnswer;

            // En server som Ollama beskærer en prompt, der er større end kontekstvinduet, uden at sige det. Modellen mister så værktøjerne, svarene
            // eller spørgsmålet og kalder det samme værktøj igen og igen (livetesten: 43 værktøjer er ca. 8.800 tokens og gik i ring med 8.192).
            if (!warnedAboutContext && contextLength is > 0)
            {
                var estimate = PromptSize.EstimateTokens(messages, offerTools ? definitions : []);
                if (estimate > contextLength * PromptSize.MaxShareOfContext)
                {
                    warnedAboutContext = true;
                    logger.LogWarning(
                        "The prompt is about {EstimatedTokens} tokens ({Tools} tools), which is more than {Percent}% of the context window of {ContextLength} tokens. " +
                        "If it is larger than the window, the model server cuts the prompt without saying so, and the model loses tools, answers or the question. " +
                        "Raise the context window of the role Chat under Model roles, or turn off functions",
                        estimate, offerTools ? definitions.Count : 0, (int)(PromptSize.MaxShareOfContext * 100), contextLength);
                }
            }

            var request = new AiChatRequestDto
            {
                Model = run.Selection.ModelName,
                Messages = messages,
                ContextLength = ContextLength(run.Adapter, run.Selection),
                KeepAlive = KeepAlive(run.Adapter, run.Selection),

                // Tænkning vises ikke og gør svaret langsommere, så den slås fra for modeller, der kan tænke.
                Think = run.Thinking ? false : null,
                Tools = offerTools ? definitions : []
            };

            var roundText = new StringBuilder();
            var requested = new List<AiToolCallDto>();
            var cancelled = false;
            await using (var chunks = run.Adapter.ChatStreamAsync(Connection(run.Selection), request, cancellationToken).GetAsyncEnumerator(cancellationToken))
            {
                while (true)
                {
                    bool more;
                    try
                    {
                        more = await chunks.MoveNextAsync();
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        cancelled = true;
                        break;
                    }

                    if (!more)
                    {
                        break;
                    }

                    var chunk = chunks.Current;
                    if (chunk.ToolCalls is { Count: > 0 })
                    {
                        requested.AddRange(chunk.ToolCalls);
                    }

                    if (chunk.Done)
                    {
                        run.PromptTokens = chunk.PromptTokens ?? run.PromptTokens;
                        run.CompletionTokens += chunk.CompletionTokens ?? 0;
                    }

                    if (!string.IsNullOrEmpty(chunk.Content))
                    {
                        // Teksten fra en ny runde (efter et værktøj eller et skub) begynder i et nyt afsnit og klistres ikke til den forrige.
                        var text = roundText.Length == 0 && run.Content.Length > 0 && run.Content[^1] != '\n' ? "\n\n" + chunk.Content : chunk.Content;
                        run.Content.Append(text);
                        roundText.Append(chunk.Content);
                        yield return new ConversationEventDto { Kind = ConversationEventKind.Delta, AssistantMessageId = run.AnswerId, Text = text };
                    }
                }
            }

            if (cancelled)
            {
                run.Status = ConversationMessageStatus.Cancelled;
                yield break;
            }

            // Uden kald er svaret færdigt, med mindre modellen holdt op uden at have svaret (ToolRoundGuard). Kald, modellen finder på uden at have
            // fået værktøjer, ignoreres.
            if (requested.Count == 0 || !offerTools)
            {
                var calledNames = run.Records.Select(x => x.Name).ToList();
                if (requested.Count == 0 && offerTools && nudges < settings.MaxNudgesPerAnswer &&
                    ToolRoundGuard.Check(roundText.ToString(), offered, calledNames) is { } reason)
                {
                    nudges++;
                    logger.LogInformation("The model stopped without answering or calling a function ({Reason}), so it gets a hidden nudge ({Nudge} of {Max})",
                        reason, nudges, settings.MaxNudgesPerAnswer);
                    var nudge = ToolRoundGuard.NudgeFor(roundText.ToString(), run.Records.Count > 0, offered, calledNames)!;
                    if (roundText.Length > 0)
                    {
                        messages.Add(new AiChatMessageDto { Role = ConversationRoles.Assistant, Content = roundText.ToString() });
                    }

                    // Rollerne skifter: efter spørgsmålet uden et svar lægges skubbet til det, i stedet for at to beskeder fra brugeren kommer efter hinanden.
                    if (messages[^1].Role == ConversationRoles.User)
                    {
                        messages[^1].Content += "\n\n" + nudge;
                    }
                    else
                    {
                        messages.Add(new AiChatMessageDto { Role = ConversationRoles.User, Content = nudge });
                    }

                    continue;
                }

                // Stadig tom: brugeren får at vide, at der ikke kom et svar, i stedet for et svar uden tekst.
                if (requested.Count == 0 && string.IsNullOrWhiteSpace(roundText.ToString()) && (run.Records.Count > 0 || string.IsNullOrWhiteSpace(run.Content.ToString())))
                {
                    var note = run.Records.Count > 0 ? ToolRoundGuard.NoAnswerAfterToolsNote : ToolRoundGuard.NoAnswerNote;
                    var text = run.Content.Length > 0 ? "\n\n" + note : note;
                    run.Content.Append(text);
                    yield return new ConversationEventDto { Kind = ConversationEventKind.Delta, AssistantMessageId = run.AnswerId, Text = text };
                }

                run.Status = ConversationMessageStatus.Complete;
                yield break;
            }

            messages.Add(new AiChatMessageDto { Role = ConversationRoles.Assistant, Content = roundText.ToString(), ToolCalls = requested });
            foreach (var toolCall in requested)
            {
                var record = await NewRecordAsync(toolCall, cancellationToken);
                yield return new ConversationEventDto { Kind = ConversationEventKind.ToolCall, AssistantMessageId = run.AnswerId, ToolCall = record };

                var result = run.Records.Count < settings.MaxCallsPerAnswer
                    ? await ExecuteToolCallAsync(run.Call, toolCall, record, cancellationToken)
                    : Refuse(record, "Loftet for værktøjskald i et svar er nået. Svar med det, du har.");
                run.Records.Add(record);
                yield return new ConversationEventDto { Kind = ConversationEventKind.ToolResult, AssistantMessageId = run.AnswerId, ToolCall = record };
                messages.Add(new AiChatMessageDto { Role = "tool", Content = result, ToolCallId = record.CallId, ToolName = record.Name });
            }
        }
    }
}
