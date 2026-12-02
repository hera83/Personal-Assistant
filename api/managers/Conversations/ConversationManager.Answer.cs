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
/// Arbejdet er stille (step 39): kun den sidste runde, den uden kald, er svaret. Teksten i en runde med kald vises ikke og gemmes ikke.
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

        /// <summary>Ingen værktøjer i dette svar (vurderingen sagde answer, step 40). Svaret streames.</summary>
        public bool NoTools { get; set; }

        /// <summary>Vurderingen sagde work: et svar uden et eneste kald, der ikke er et spørgsmål, får et skub (ToolRoundGuard.Reason.ExpectedCall).</summary>
        public bool ExpectsCall { get; set; }

        /// <summary>Det endelige svar, som brugeren ser og som gemmes. Mellemtekst fra runder med værktøjskald kommer aldrig med.</summary>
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

    private static ConversationEventDto DeltaEvent(Guid answerId, string text) =>
        new() { Kind = ConversationEventKind.Delta, AssistantMessageId = answerId, Text = text };

    /// <summary>
    /// En skjult instruktion til modellen (skub eller bed om det endelige svar). Den lægges til brugerens besked, hvis den er den sidste, så to
    /// beskeder fra brugeren ikke kommer efter hinanden, ellers som en ny besked fra brugeren. Den gemmes og vises aldrig.
    /// </summary>
    private static void AddHiddenInstruction(List<AiChatMessageDto> messages, string instruction)
    {
        if (messages[^1].Role == ConversationRoles.User)
        {
            messages[^1].Content += "\n\n" + instruction;
        }
        else
        {
            messages.Add(new AiChatMessageDto { Role = ConversationRoles.User, Content = instruction });
        }
    }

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

        // Et sidste kald uden værktøjer (step 39), når modellen har brugt værktøjer, men ikke selv giver et svar efter skubbene.
        var finalRound = false;

        // Når loftet er nået, får modellen ingen værktøjer og skal svare med det, den har. Et skub koster en runde, men ikke et kald, og det
        // sidste kald uden værktøjer er den ene ekstra runde.
        for (var round = 0; round <= settings.MaxCallsPerAnswer + settings.MaxNudgesPerAnswer + 1; round++)
        {
            var offerTools = !run.NoTools && !finalRound && definitions.Count > 0 && run.Records.Count < settings.MaxCallsPerAnswer;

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

            // Uden værktøjer kan en runde ikke indeholde et kald, så dens tekst er svaret og streames med det samme. Med værktøjer er en runde enten
            // arbejde (kald, og teksten vises ikke) eller svaret, og det ved vi først, når runden er slut (step 39).
            var streaming = !offerTools;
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
                        roundText.Append(chunk.Content);
                        if (streaming)
                        {
                            run.Content.Append(chunk.Content);
                            yield return DeltaEvent(run.AnswerId, chunk.Content);
                        }
                    }
                }
            }

            if (cancelled)
            {
                run.Status = ConversationMessageStatus.Cancelled;
                yield break;
            }

            // Uden kald er runden svaret, med mindre modellen holdt op uden at have svaret (ToolRoundGuard). Kald, modellen finder på uden at have
            // fået værktøjer, ignoreres.
            if (requested.Count == 0 || !offerTools)
            {
                var text = roundText.ToString();
                if (requested.Count == 0 && offerTools && settings.MaxNudgesPerAnswer > 0)
                {
                    var calledNames = run.Records.Select(x => x.Name).ToList();
                    var reason = ToolRoundGuard.Check(text, offered, calledNames);
                    var nudge = reason is null ? null : ToolRoundGuard.NudgeFor(text, run.Records.Count > 0, offered, calledNames);
                    if (reason is null && run.ExpectsCall && run.Records.Count == 0 && ToolRoundGuard.NeedsCall(text))
                    {
                        reason = ToolRoundGuard.Reason.ExpectedCall;
                        nudge = ToolRoundGuard.ExpectedCallMessage;
                    }

                    if (reason is not null)
                    {
                        if (nudges < settings.MaxNudgesPerAnswer)
                        {
                            nudges++;
                            logger.LogInformation("The model stopped without answering or calling a function ({Reason}), so it gets a hidden nudge ({Nudge} of {Max})",
                                reason, nudges, settings.MaxNudgesPerAnswer);

                            // Teksten fra runden vises ikke og står ikke i prompten: modellen skal ikke se sin egen kommentar og gentage den.
                            AddHiddenInstruction(messages, nudge!);
                            continue;
                        }

                        // Skubbene er brugt. En tom runde og et kald skrevet som tekst er ikke et svar. Har modellen brugt værktøjer, får den et sidste
                        // kald uden værktøjer, ellers får brugeren en ærlig tekst. En indledning, der ikke blev til et kald, vises som den er.
                        if (reason is ToolRoundGuard.Reason.ClaimsDone)
                        {
                            // Påstår, at noget er gjort, uden at en funktion er kaldt: en ærlig tekst i stedet for en påstand, der ikke passer. Kun når vurderingen
                            // sagde, at opgaven kræver et værktøj (ExpectsCall). Ellers kan teksten være et almindeligt svar, og den vises som den er.
                            if (run.ExpectsCall)
                            {
                                text = ToolRoundGuard.NotDoneNote;
                            }
                        }
                        else if (reason is ToolRoundGuard.Reason.Empty or ToolRoundGuard.Reason.TextCall)
                        {
                            if (run.Records.Count > 0 && !finalRound)
                            {
                                finalRound = true;
                                AddHiddenInstruction(messages, ToolRoundGuard.FinalAnswerMessage);
                                continue;
                            }

                            text = string.Empty;
                        }
                    }
                }

                if (!streaming && !string.IsNullOrWhiteSpace(text))
                {
                    text = text.Trim();
                    run.Content.Append(text);
                    yield return DeltaEvent(run.AnswerId, text);
                }

                // Stadig tom: brugeren får at vide, at der ikke kom et svar, i stedet for et svar uden tekst.
                if (string.IsNullOrWhiteSpace(run.Content.ToString()))
                {
                    var note = run.Records.Count > 0 ? ToolRoundGuard.NoAnswerAfterToolsNote : ToolRoundGuard.NoAnswerNote;
                    run.Content.Append(note);
                    yield return DeltaEvent(run.AnswerId, note);
                }

                run.Status = ConversationMessageStatus.Complete;
                yield break;
            }

            // En runde med kald er arbejde: teksten foran kaldet (indledningen og kommentarerne) vises ikke og gemmes ikke, og modellen ser kun kaldet.
            if (roundText.Length > 0)
            {
                logger.LogDebug("Dropped {Characters} characters of text written before {Calls} function calls", roundText.Length, requested.Count);
            }

            messages.Add(new AiChatMessageDto { Role = ConversationRoles.Assistant, Content = string.Empty, ToolCalls = requested });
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
