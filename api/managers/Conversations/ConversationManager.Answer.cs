using System.Text.Json;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.ModelRoles.Dtos;
using api.Tools;
using api.Tools.Chart;
using api.Tools.Diagram;
using api.Tools.DocumentReading;
using api.Tools.DocumentReadingAloud;
using api.Tools.DocumentWriting;
using api.Tools.ReminderCreating;

namespace api.Managers.Conversations;

/// <summary>
/// Modelløkken, som både et svar i en samtale (ConversationManager.Send.cs) og et svar i et møde (ConversationManager.Meetings.cs) bruger:
/// modellen svarer eller kalder værktøjer, indtil den svarer uden kald (tools.md regel 12-13). Kalderen gemmer svaret og sender Done.
/// Arbejdet er stille (step 39): kun den sidste runde, den uden kald, er svaret. Teksten i en runde med kald vises ikke og gemmes ikke.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Nye forsøg pr. svar, når sprogmodellens server fejler, før noget er vist (Conversations:ServerRetries, step 87).</summary>
    public const int DefaultServerRetries = 2;
    public const int MaxServerRetries = 5;

    /// <summary>Sekunder mellem forsøgene (Conversations:ServerRetryDelaySeconds), så serveren kan nå at starte modellen igen.</summary>
    public const int DefaultServerRetryDelaySeconds = 2;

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

        /// <summary>
        /// Funktionerne, modellen får i runderne, og deres skønnede størrelse (step 83). Sættes af RunModelAsync, så funktionssvarene får den plads,
        /// der er tilbage med dem.
        /// </summary>
        public List<AiToolDefinitionDto> Definitions { get; set; } = [];
        public int ToolTokens { get; set; }

        /// <summary>
        /// Funktionerne, der er valgt til svaret, når de ikke alle kan være der (step 84, PlanTools), med find_functions sidst. null: alle funktioner
        /// sendes. Modellen kan stadig kalde alle tilgængelige funktioner (Available), og find_functions lægger de fundne til Definitions.
        /// </summary>
        public List<AiToolDefinitionDto>? SelectedDefinitions { get; set; }

        /// <summary>Om ikke alle funktioner er med, og modellen har find_functions (step 84).</summary>
        public bool ToolsSelected => SelectedDefinitions is not null;

        /// <summary>
        /// Hvor mange tokens prompten højst må fylde (PromptSize.Budget), eller null, når serveren ikke kender kontekstvinduet (step 83). Sættes af
        /// PrepareBudget.
        /// </summary>
        public int? Budget { get; set; }

        public bool BudgetPrepared { get; set; }

        /// <summary>Indekset i Messages på brugerens nyeste besked. Den og alt efter den (svarets arbejde) fjernes aldrig fra prompten (step 83).</summary>
        public int LatestUserIndex { get; set; }

        /// <summary>Samtalens projekt, som siden kender det (step 67). Skifter et funktionskald det, får siden conversation_project.</summary>
        public Guid? ProjectId { get; set; }

        /// <summary>
        /// Kald, samtalen selv laver, før modellen svarer (step 68: open_project og create_project, når brugeren beder om et projekt). De går
        /// gennem de samme tilladelser og den samme bekræftelse som modellens egne kald, og modellen ser kaldet og resultatet.
        /// </summary>
        public List<AiToolCallDto> ForcedCalls { get; } = [];

        /// <summary>Ingen værktøjer i dette svar (vurderingen sagde answer, step 40). Svaret streames.</summary>
        public bool NoTools { get; set; }

        /// <summary>Vurderingen sagde work: et svar uden et eneste kald, der ikke er et spørgsmål, får et skub (ToolRoundGuard.Reason.ExpectedCall).</summary>
        public bool ExpectsCall { get; set; }

        /// <summary>
        /// Skubbet, når ExpectsCall er sat, og svaret ikke har kaldt noget. En dokumentopgave (step 65) får et skub, der siger, hvad opgaven er
        /// (ToolRoundGuard.ReadAloudTaskMessage, SaveTaskMessage eller DocumentTaskMessage), og det bruges også, når modellen skrev om kaldet eller
        /// skrev det som tekst.
        /// </summary>
        public string ExpectedCallNudge { get; set; } = ToolRoundGuard.ExpectedCallMessage;

        /// <summary>Om ExpectedCallNudge er et skub til en bestemt opgave (dokumentopgaver, step 65) og ikke det generelle.</summary>
        public bool HasTaskNudge => ExpectedCallNudge != ToolRoundGuard.ExpectedCallMessage;

        /// <summary>Om brugeren har bedt om at gemme et dokument (step 65), så en fil skrevet som tekst gemmes med create_file.</summary>
        public bool SavesDocument => ExpectedCallNudge == ToolRoundGuard.SaveTaskMessage;

        /// <summary>Om svaret har gemt eller rettet et dokument (et kald af create_file eller edit_file, også et, der fejlede eller blev afvist).</summary>
        public bool HasSaved => Records.Any(x => x.Name is DocumentWritingTool.CreateFileFunction or DocumentWritingTool.EditFileFunction);

        /// <summary>Om den sidste udvej i en opgave om at gemme eller læse op (DocumentDraft eller ReadAloudDraft) er prøvet. Højst én gang pr. svar.</summary>
        public bool DraftRequested { get; set; }

        /// <summary>Om brugeren har bedt om at få et dokument læst op eller svarer på oplæsningens spørgsmål (step 65).</summary>
        public bool ReadsAloud { get; set; }

        /// <summary>Dokumentets sti, når beskeden svarer på spørgsmålet om, hvad der skal springes over i oplæsningen (step 65), ellers null.</summary>
        public string? ReadAloudPath { get; set; }

        /// <summary>Om beskeden er en opgave om at finde og læse et dokument (skubbet DocumentTaskMessage, step 65).</summary>
        public bool ReadsDocument => ExpectedCallNudge == ToolRoundGuard.DocumentTaskMessage;

        /// <summary>Om beskeden nævner et af brugerens dokumenter ved navn (DocumentTaskContext.MentionsDocuments, step 65).</summary>
        public bool NamesDocument { get; set; }

        /// <summary>
        /// Opgaven, når brugeren har bedt om at få noget skrevet i projektbeskrivelsen eller tilføjet en note i projektet (step 71), eller om at gemme en
        /// oplysning eller en teknisk note på en person (step 79, PersonWriteTask).
        /// </summary>
        public WriteTask? WriteTask { get; set; }

        /// <summary>Beskeden i en opgave om en påmindelse (step 94): kald af create_reminder får tiden rettet efter den (ReminderTask.CorrectArguments).</summary>
        public string? ReminderRequest { get; set; }

        /// <summary>
        /// Om svaret har en skriveopgave og endnu ikke har kaldt dens funktion eller en af dem, der også gør den (WriteTask.AlsoDone). Også et kald, der
        /// fejlede eller blev afvist, tæller.
        /// </summary>
        public bool WriteTaskPending => WriteTask is { } task && !Records.Any(x => task.IsDoneBy(x.Name));

        /// <summary>
        /// Om en påstand om, at noget er skrevet i projektbeskrivelsen eller tilføjet som en note, uden kaldet bliver til en skriveopgave
        /// (WriteTask.ForClaim, step 71). Kun i en samtale i et projekt, når beskeden ikke allerede er en opgave, et spørgsmål eller en oplæsning.
        /// </summary>
        public bool WritesClaims { get; set; }

        /// <summary>Om brugeren har bedt om et diagram (ChartRequest, step 95): så skubbes svaret, hvis tallene er hentet, og diagrammet ikke er vist.</summary>
        public bool ChartRequested { get; set; }

        /// <summary>Om svaret har vist et diagram. Et kald, der fejlede (fx fordi modellen kaldte show_chart i samme runde som funktionen, der skulle give tallene), tæller ikke med: målingen i step 97 viste, at modellen så påstod, at diagrammet var vist.</summary>
        public bool HasChart => Records.Any(x => x.Name == ChartTool.FunctionName && x.Ok);

        /// <summary>Om brugeren har bedt om et procesdiagram (DiagramRequest, step 98): så skubbes svaret, hvis det ikke har kaldt show_diagram, og koden i teksten bliver et kald.</summary>
        public bool DiagramRequested { get; set; }

        /// <summary>
        /// Om beskeden og samtalen har noget at tegne (DiagramRequest.HasMaterial, step 100). Så er et spørgsmål fra modellen (»Hvad skal diagrammet hedde?«) ikke på
        /// sin plads: målingen viste, at den lille model spurgte om titlen og om data i stedet for at tegne det, brugeren havde skrevet. Uden noget at tegne
        /// (»Tegn processen som et flowdiagram«) får spørgsmålet lov at stå.
        /// </summary>
        public bool DiagramHasMaterial { get; set; }

        /// <summary>Om svaret har vist et procesdiagram. Et kald, der fejlede (koden kunne ikke bruges), tæller ikke med, så modellen får skubbet og udvejen.</summary>
        public bool HasDiagram => Records.Any(x => x.Name == DiagramTool.FunctionName && x.Ok);

        /// <summary>Om svaret har kaldt read_document_aloud (også et kald, der fejlede, eller som spurgte brugeren).</summary>
        public bool HasReadAloud => Records.Any(x => x.Name == DocumentReadingAloudTool.FunctionName);

        /// <summary>Det endelige svar, som brugeren ser og som gemmes. Mellemtekst fra runder med værktøjskald kommer aldrig med.</summary>
        public StringBuilder Content { get; } = new();
        public List<ToolCallRecordDto> Records { get; } = [];
        public ConversationMessageStatus Status { get; set; } = ConversationMessageStatus.Failed;
        public int? PromptTokens { get; set; }
        public int CompletionTokens { get; set; }
        public Stopwatch Stopwatch { get; } = Stopwatch.StartNew();
    }

    /// <summary>Så mange gange gøres kode i teksten til et kald af show_diagram, når kaldene fejler (koden kunne ikke tegnes). Så vises teksten, som den er.</summary>
    private const int MaxFailedDiagramConversions = 2;

    /// <summary>Det, der skal stå mellem teksten, der allerede er vist, og en ny runde: en tom linje, uden at lægge til, hvad der allerede er der.</summary>
    private static string Separator(StringBuilder content) => content.Length switch
    {
        0 => string.Empty,
        1 => content[0] == '\n' ? "\n" : "\n\n",
        _ => content[^1] != '\n' ? "\n\n" : content[^2] == '\n' ? string.Empty : "\n"
    };

    private static int FailedDiagramCalls(AnswerRun run) => run.Records.Count(x => x.Name == DiagramTool.FunctionName && !x.Ok);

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
    /// Streamer svaret som Delta, ToolCall og ToolResult. Stop er et forventet udfald (Cancelled). En forbigående fejl fra serveren, før noget af
    /// runden er vist, giver Retrying og et nyt forsøg (step 87). Andre fejl går videre til kalderen, som gemmer svaret med status Failed.
    /// </summary>
    private async IAsyncEnumerable<ConversationEventDto> RunModelAsync(AnswerRun run, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var settings = run.Call.Settings;
        var messages = run.Messages;
        PrepareBudget(run);
        var definitions = run.Definitions;
        var contextLength = ContextLength(run.Adapter, run.Selection);

        // Tilsynet (step 35): holder modellen op uden at have svaret, får den et skjult skub, højst MaxNudgesPerAnswer gange pr. svar.
        var offered = run.Available.Select(x => new ToolRoundGuard.Offered(x.Function.Name, x.Tool.DisplayName)).ToList();
        if (run.ToolsSelected)
        {
            // find_functions er også en funktion, modellen kan nævne eller skrive som tekst (step 84).
            offered.Add(new ToolRoundGuard.Offered(ToolSelection.FindFunctionsName, ToolSelection.FindFunctionsDisplayName));
        }

        var nudges = 0;

        // Nye forsøg, når serveren fejler, før noget af svaret er vist (step 87). Højst ServerRetries i alt pr. svar.
        var serverRetries = Math.Clamp(configuration.GetValue("Conversations:ServerRetries", DefaultServerRetries), 0, MaxServerRetries);
        var serverRetryDelay = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Conversations:ServerRetryDelaySeconds", DefaultServerRetryDelaySeconds), 0, 30));
        var serverRetriesUsed = 0;

        // Et sidste kald uden værktøjer (step 39), når modellen har brugt værktøjer, men ikke selv giver et svar efter skubbene.
        var finalRound = false;

        // Kald, samtalen selv laver, før modellen svarer (step 68). Modellen ser dem som sine egne og svarer ud fra resultatet.
        if (run.ForcedCalls.Count > 0)
        {
            List<AiToolCallDto> forced = [.. run.ForcedCalls];
            run.ForcedCalls.Clear();
            messages.Add(new AiChatMessageDto { Role = ConversationRoles.Assistant, Content = string.Empty, ToolCalls = forced });
            await foreach (var callEvent in RunCallsAsync(run, forced, cancellationToken))
            {
                yield return callEvent;
            }
        }

        // Når loftet er nået, får modellen ingen værktøjer og skal svare med det, den har. Et skub koster en runde, men ikke et kald, og det
        // sidste kald uden værktøjer er den ene ekstra runde.
        for (var round = 0; round <= settings.MaxCallsPerAnswer + settings.MaxNudgesPerAnswer + 1; round++)
        {
            var offerTools = !run.NoTools && !finalRound && definitions.Count > 0 && run.Records.Count < settings.MaxCallsPerAnswer;

            // En server som Ollama skærer en prompt, der er større end kontekstvinduet, uden at sige det. Modellen mister så værktøjerne, svarene
            // eller spørgsmålet og kalder det samme værktøj igen og igen eller svarer på noget helt andet (step 82). Prompten gøres mindre (PromptFit):
            // ældre funktionssvar korte, så de ældste beskeder. Er der stadig ikke plads til funktionerne, men modellen har arbejdet, svarer den med det,
            // den har. Ellers sendes prompten ikke, og brugeren får at vide hvorfor.
            if (run.Budget is { } budget)
            {
                var fit = FitPrompt(run, offerTools, budget);
                if (!fit.Fits && offerTools && run.Records.Count > 0)
                {
                    offerTools = false;
                    finalRound = true;
                    AddHiddenInstruction(messages, ToolRoundGuard.FinalAnswerMessage);
                    fit = FitPrompt(run, offerTools, budget);
                }

                if (!fit.Fits)
                {
                    logger.LogWarning(
                        "The prompt is about {EstimatedTokens} tokens ({Tools} tools), which is more than the {Budget} tokens there is room for in the context window of " +
                        "{ContextLength} tokens, so it is not sent. Raise the context window of the role Chat under Model roles, or turn off functions",
                        fit.Tokens, offerTools ? definitions.Count : 0, budget, contextLength);
                    var note = PromptFit.TooLargeNote(contextLength ?? 0);
                    run.Content.Append(note);
                    yield return DeltaEvent(run.AnswerId, note);
                    run.Status = ConversationMessageStatus.Complete;
                    yield break;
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

            // Step 101: en runde uden værktøjer streames ord for ord, og det var her, brugerens procesdiagram stod som kode i chatten, fordi modellen skrev
            // Mermaid-koden som tekst og ikke kunne kalde funktionen. Kan show_diagram bruges, holdes en kodeblok med et diagram tilbage (DiagramFence), til runden er
            // slut. Så bliver koden et kald, og ellers vises teksten, som den er, bare senere. emitted er det, der er vist af roundText.
            var holdDiagrams = streaming && !run.HasDiagram && FailedDiagramCalls(run) < MaxFailedDiagramConversions &&
                               offered.Any(x => x.Function == DiagramTool.FunctionName);
            var holding = false;
            var emitted = 0;
            var ownCalls = false;
            var separatorDue = run.Content.Length > 0;

            // Fejler serveren, før noget af runden er vist for brugeren, sendes runden igen (step 87): en delt server stopper af og til modellen midt i et
            // svar ("model runner has unexpectedly stopped" eller "unexpected EOF"), og det går som regel over med det samme. Er en del af svaret vist,
            // eller er forsøgene brugt, går fejlen videre som før, så brugeren aldrig ser det samme svar to gange.
            while (true)
            {
                AiServerException? failure = null;
                var shown = false;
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
                        catch (AiServerException ex) when (!shown && serverRetriesUsed < serverRetries && AiServerErrors.IsTransient(ex))
                        {
                            failure = ex;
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
                                var upTo = roundText.Length;
                                if (holdDiagrams && (holding || chunk.Content.Contains('`')))
                                {
                                    var hold = DiagramFence.HoldFrom(roundText.ToString());
                                    holding = hold >= 0;
                                    if (holding)
                                    {
                                        upTo = Math.Max(hold, emitted);
                                    }
                                }

                                if (upTo > emitted)
                                {
                                    var visible = roundText.ToString(emitted, upTo - emitted);
                                    emitted = upTo;
                                    if (separatorDue)
                                    {
                                        // Tekst fra en tidligere runde står allerede i svaret (teksten før et diagram): en tom linje imellem.
                                        visible = Separator(run.Content) + visible.TrimStart();
                                        separatorDue = false;
                                    }

                                    shown = true;
                                    run.Content.Append(visible);
                                    yield return DeltaEvent(run.AnswerId, visible);
                                }
                            }
                        }
                    }
                }

                if (failure is null || cancelled)
                {
                    break;
                }

                serverRetriesUsed++;
                roundText.Clear();
                requested.Clear();
                emitted = 0;
                holding = false;
                logger.LogWarning("The AI server failed before any of the answer was shown ({StatusCode}: {Error}), so the round is sent again ({Attempt} of {MaxAttempts})",
                    (int)failure.StatusCode, failure.Message, serverRetriesUsed, serverRetries);
                yield return new ConversationEventDto
                {
                    Kind = ConversationEventKind.Retrying,
                    AssistantMessageId = run.AnswerId,
                    Attempt = serverRetriesUsed,
                    MaxAttempts = serverRetries
                };

                try
                {
                    await Task.Delay(serverRetryDelay, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }
            }

            if (cancelled)
            {
                run.Status = ConversationMessageStatus.Cancelled;
                yield break;
            }

            // Step 101: det, der blev holdt tilbage, er enten et diagram, modellen skrev som kode (så bliver det et kald af show_diagram, og koden vises aldrig),
            // eller noget andet (så vises det nu). Indledningen foran koden er vist. Er brugeren ikke blevet bedt om et diagram, tæller kun et svar, der næsten kun er
            // kode (DiagramDraft.IsMostlyCode): en forklaring med et kodeeksempel er ikke et diagram.
            if (holdDiagrams && roundText.Length > emitted)
            {
                var held = roundText.ToString(emitted, roundText.Length - emitted);
                var codeCalls = run.DiagramRequested || DiagramDraft.IsMostlyCode(roundText.ToString())
                    ? DiagramDraft.FromText(held, DiagramTool.FunctionName)
                    : [];
                if (codeCalls.Count > 0)
                {
                    logger.LogInformation("The model wrote {Count} diagram(s) as text in an answer without functions, so they are shown with {Function}",
                        codeCalls.Count, DiagramTool.FunctionName);
                    requested.AddRange(codeCalls);
                    ownCalls = true;
                    roundText.Length = emitted;
                }
                else
                {
                    var visible = separatorDue ? Separator(run.Content) + held.TrimStart() : held;
                    emitted = roundText.Length;
                    run.Content.Append(visible);
                    yield return DeltaEvent(run.AnswerId, visible);
                }
            }

            // Er hele teksten ét kald af en tilbudt funktion, skrevet som tekst, køres det som et kald (step 65, TextToolCall). I en opgave om at gemme
            // er en fil skrevet som tekst (stien på første linje og så indholdet) et kald af create_file. Det går gennem de samme tilladelser og den samme
            // bekræftelse som et rigtigt kald.
            if (requested.Count == 0 && offerTools)
            {
                var roundContent = roundText.ToString();
                var textCall = TextToolCall.TryParse(roundContent, offered.Select(x => x.Function).ToList()) ??
                    (run.SavesDocument && offered.Any(x => x.Function == DocumentWritingTool.CreateFileFunction) &&
                     !run.Records.Any(x => x.Name == DocumentWritingTool.CreateFileFunction)
                        ? TextToolCall.TryParseFile(roundContent, DocumentWritingTool.CreateFileFunction)
                        : null);
                if (textCall is not null)
                {
                    logger.LogInformation("The model wrote a call to {Function} as text, so it is run as a call", textCall.Name);
                    requested.Add(textCall);
                    roundText.Clear();
                }
                else if ((run.DiagramRequested || DiagramDraft.IsMostlyCode(roundContent)) && !run.HasDiagram &&
                         FailedDiagramCalls(run) < MaxFailedDiagramConversions && offered.Any(x => x.Function == DiagramTool.FunctionName))
                {
                    // Step 98: modellen skrev Mermaid-koden som tekst (en kodeblok) i stedet for at kalde show_diagram. Koden bliver kaldet, så diagrammet
                    // vises, og teksten rundt om vises ikke. Højst DiagramDraft.MaxFromText kodeblokke, og værktøjet tjekker koden.
                    var codeCalls = DiagramDraft.FromText(roundContent, DiagramTool.FunctionName);
                    if (codeCalls.Count > 0)
                    {
                        logger.LogInformation("The model wrote {Count} diagram(s) as text, so they are shown with {Function}", codeCalls.Count, DiagramTool.FunctionName);
                        requested.AddRange(codeCalls);
                        roundText.Clear();
                    }
                }
            }

            // Den sidste udvej i en opgave om at gemme eller læse op (step 65, DocumentDraft og ReadAloudDraft): skubbene er brugt, og funktionen er ikke
            // kaldt. Modellen skriver dokumentet og stien (eller stien til oplæsningen) i et skjult kald med et JSON-skema, og det køres som et kald med
            // de samme tilladelser og den samme bekræftelse. Højst én gang pr. svar.
            //
            // Step 97: i en opgave om et diagram kommer den allerede efter ét skub. Målingen viste, at modellen, der havde hentet tallene og påstod, at der
            // var et diagram, gjorde det igen efter det andet skub også, så det andet kald er spildt.
            var chartDraftDue = run.ChartRequested && !run.HasChart && nudges >= 1 && offered.Any(x => x.Function == ChartTool.FunctionName) &&
                                run.Records.Any(x => x.Ok && x.Name != ChartTool.FunctionName) && !ToolRoundGuard.IsQuestionToUser(roundText.ToString());
            //
            // Step 98: det samme i en opgave om et procesdiagram, men uden at der skal være hentet noget først, for processen kan stå i samtalen. Skal
            // modellen først læse et dokument, og har den ikke gjort det, går opslagets udvej først.
            //
            // Step 100: et spørgsmål fra modellen stopper den ikke, når der er noget at tegne (»Hvad skal diagrammet hedde?«, »Kan du bekræfte …?«).
            var diagramDraftDue = run.DiagramRequested && !run.HasDiagram && nudges >= 1 && offered.Any(x => x.Function == DiagramTool.FunctionName) &&
                                  !(run.ReadsDocument && run.Records.Count == 0) &&
                                  (run.DiagramHasMaterial || !ToolRoundGuard.IsQuestionToUser(roundText.ToString()));
            if (requested.Count == 0 && offerTools && settings.MaxNudgesPerAnswer > 0 && !run.DraftRequested &&
                (nudges >= settings.MaxNudgesPerAnswer || chartDraftDue || diagramDraftDue))
            {
                if (diagramDraftDue)
                {
                    run.DraftRequested = true;
                    var diagram = await WriteDiagramCallAsync(run, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not show the process diagram after the nudge, so it wrote the code as JSON: {Outcome}",
                        diagram is null ? "nothing readable, so no diagram is shown" : "show_diagram is called");
                    if (diagram is not null)
                    {
                        requested.Add(diagram);
                        roundText.Clear();
                    }
                }
                else if (chartDraftDue)
                {
                    run.DraftRequested = true;
                    var chart = await WriteChartCallAsync(run, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not show the chart after the nudge, so it wrote the title as JSON: {Outcome}",
                        chart is null ? "nothing readable, so no chart is shown" : "show_chart is called");
                    if (chart is not null)
                    {
                        requested.Add(chart);
                        roundText.Clear();
                    }
                }
                else if (run.SavesDocument && !run.HasSaved && offered.Any(x => x.Function == DocumentWritingTool.CreateFileFunction))
                {
                    run.DraftRequested = true;
                    var draft = await WriteDraftAsync(run, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not save the document after the nudges, so it wrote it as JSON: {Outcome}",
                        draft is null ? "no document, so nothing is saved" : "saved with create_file after the approval");
                    if (draft is not null)
                    {
                        requested.Add(draft);
                        roundText.Clear();
                    }
                }
                else if (run is { WriteTaskPending: true, WriteTask: { } writeTask } && offered.Any(x => x.Function == writeTask.Function) &&
                         (!writeTask.AllowsQuestion || !roundText.ToString().TrimEnd().EndsWith('?')))
                {
                    // Step 71 og 79: modellen har ikke skrevet i projektbeskrivelsen, tilføjet noten eller gemt på personen efter skubbene. Den skriver
                    // argumenterne som JSON, og funktionen kaldes med dem. Et spørgsmål til brugeren (fx hvad der skal skrives) rører det ikke.
                    run.DraftRequested = true;
                    var call = await WriteTaskCallAsync(run, writeTask, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not call {Function} after the nudges, so it wrote the arguments as JSON: {Outcome}",
                        writeTask.Function, call is null ? "nothing readable, so nothing is written" : "the function is called");
                    if (call is not null)
                    {
                        requested.Add(call);
                        roundText.Clear();
                    }
                }
                else if (run.ReadsAloud && !run.HasReadAloud && offered.Any(x => x.Function == DocumentReadingAloudTool.FunctionName))
                {
                    run.DraftRequested = true;
                    var readAloud = await WriteReadAloudCallAsync(run, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not start the reading after the nudges, so it wrote the path as JSON: {Outcome}",
                        readAloud is null ? "no path, so nothing is read aloud" : "read_document_aloud is called");
                    if (readAloud is not null)
                    {
                        requested.Add(readAloud);
                        roundText.Clear();
                    }
                }
                else if (run.ReadsDocument && run.Records.Count == 0 && offered.Any(x => x.Function == DocumentReadingTool.ReadFileFunction) &&
                         (ToolRoundGuard.Check(roundText.ToString(), offered, []) is ToolRoundGuard.Reason.Empty or ToolRoundGuard.Reason.Announces or
                              ToolRoundGuard.Reason.MentionsTool or ToolRoundGuard.Reason.TextCall ||
                          run.NamesDocument && !roundText.ToString().Contains('?')))
                {
                    // Et opslag, hvor modellen kun sagde »Jeg henter lige dine mødenoter …« (eller intet), eller hvor beskeden nævner et dokument ved navn,
                    // og modellen svarede uden at læse det (»Her er dine mødenoter med Peter Hansen.« og stien): den skriver stien, dokumentet læses, og
                    // modellen svarer ud fra det. Et spørgsmål til brugeren og et svar ud fra titeltræet uden et dokument nævnt ved navn (fx en liste
                    // over dokumenterne) rører det ikke.
                    run.DraftRequested = true;
                    var read = await WriteReadCallAsync(run, roundText.ToString(), definitions, cancellationToken);
                    logger.LogInformation("The model did not look up the document after the nudges, so it wrote the path as JSON: {Outcome}",
                        read is null ? "no path, so nothing is read" : "read_file is called");
                    if (read is not null)
                    {
                        requested.Add(read);
                        roundText.Clear();
                    }
                }
            }

            // Uden kald er runden svaret, med mindre modellen holdt op uden at have svaret (ToolRoundGuard). Kald, modellen finder på uden at have
            // fået værktøjer, ignoreres.
            if (requested.Count == 0 || !offerTools && !ownCalls)
            {
                var text = roundText.ToString();
                if (requested.Count == 0 && offerTools && settings.MaxNudgesPerAnswer > 0)
                {
                    var calledNames = run.Records.Select(x => x.Name).ToList();
                    var reason = ToolRoundGuard.Check(text, offered, calledNames);
                    var nudge = reason is null ? null : ToolRoundGuard.NudgeFor(text, run.Records.Count > 0, offered, calledNames);
                    if (run is { WritesClaims: true, WriteTask: null } &&
                        WriteTask.ForClaim(text, offered.Select(x => x.Function).ToList()) is { } claimed && calledNames.All(x => x != claimed.Function))
                    {
                        // Step 71: modellen siger, at den har skrevet i projektbeskrivelsen eller tilføjet en note, uden at have kaldt funktionen. Så er det
                        // opgaven: den får opgavens skub og sidste udvej, så det sker, som den sagde (projektbeskrivelsen springer dubletter over).
                        logger.LogInformation("The answer claims {Function} is done without the call, so it becomes the task", claimed.Function);
                        run.WriteTask = claimed;
                        run.ExpectedCallNudge = claimed.Nudge;
                    }

                    if (run.SavesDocument && !run.HasSaved && ToolRoundGuard.ClaimsSaved(text) ||
                        run.ReadsAloud && !run.HasReadAloud && ToolRoundGuard.ClaimsReadingAloud(text) ||
                        run.WriteTaskPending && WriteTask.ClaimsDone(text) ||
                        run.ChartRequested && !run.HasChart && ToolRoundGuard.ClaimsChart(text) ||
                        run.DiagramRequested && !run.HasDiagram && ToolRoundGuard.ClaimsDiagram(text))
                    {
                        // I en opgave om at gemme er »… er gemt« uden et kald af create_file eller edit_file en påstand, der ikke passer, og i en
                        // oplæsningsopgave »oplæsningen er startet« uden et kald af read_document_aloud (step 65). Det samme er »her er diagrammet« uden et
                        // kald af show_chart, når brugeren har bedt om et diagram (step 95).
                        reason = ToolRoundGuard.Reason.ClaimsDone;
                        nudge = run.ExpectedCallNudge;
                    }
                    else if (reason is null && run.DiagramRequested && !run.HasDiagram && !string.IsNullOrWhiteSpace(text) &&
                             (run.DiagramHasMaterial || !ToolRoundGuard.IsQuestionToUser(text)))
                    {
                        // Step 98: brugeren bad om et procesdiagram, og modellen svarer med tekst uden at vise det (en forklaring af trinene). Et spørgsmål til
                        // brugeren (fx hvilken proces der menes) får lov at stå, når beskeden ikke har noget at tegne (step 100).
                        reason = ToolRoundGuard.Reason.ExpectedCall;
                        nudge = ToolRoundGuard.DiagramTaskMessage;
                    }
                    else if (reason is null && run.DiagramRequested && !run.HasDiagram && ToolRoundGuard.IsQuestionToUser(text))
                    {
                        // Step 98: et spørgsmål til brugeren (fx hvilken proces der menes) får lov at stå, også selv om vurderingen er sprunget over.
                    }
                    else if (reason is null && run.ChartRequested && !run.HasChart && run.Records.Any(x => x.Ok) && !ToolRoundGuard.IsQuestionToUser(text))
                    {
                        // Step 95: brugeren bad om et diagram, tallene er hentet, men modellen svarer uden at vise det (fx med tallene som tekst). Et
                        // spørgsmål til brugeren (fx om formen) får lov at stå.
                        reason = ToolRoundGuard.Reason.ExpectedCall;
                        nudge = ToolRoundGuard.ChartTaskMessage;
                    }
                    else if (reason is null && run.ExpectsCall && run.Records.Count == 0 && ToolRoundGuard.NeedsCall(text))
                    {
                        reason = ToolRoundGuard.Reason.ExpectedCall;
                        nudge = run.ExpectedCallNudge;
                    }
                    else if (reason is null && run.WriteTaskPending && ToolRoundGuard.NeedsCall(text) &&
                             (run.WriteTask?.AllowsQuestion == false || !text.TrimEnd().EndsWith('?')))
                    {
                        // Step 71 og 79: et svar på en skriveopgave, der ikke har skrevet noget, også efter et kald af read_file eller get_person. Et
                        // spørgsmål til brugeren får lov at stå.
                        reason = ToolRoundGuard.Reason.ExpectedCall;
                        nudge = run.ExpectedCallNudge;
                    }
                    else if (reason is ToolRoundGuard.Reason.Empty or ToolRoundGuard.Reason.MentionsTool or ToolRoundGuard.Reason.Announces or
                                 ToolRoundGuard.Reason.TextCall &&
                             run.ExpectsCall && run.Records.Count == 0 && run.HasTaskNudge)
                    {
                        // En dokumentopgave, hvor modellen svarede tomt, skrev om funktionen eller skrev kaldet som tekst: skubbet siger, hvad opgaven er (step 65).
                        nudge = run.ExpectedCallNudge;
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
            await foreach (var callEvent in RunCallsAsync(run, requested, cancellationToken))
            {
                yield return callEvent;
            }
        }
    }

    /// <summary>
    /// Budgettet til svaret (step 83), regnet én gang: funktionerne (de valgte, når ikke alle kan være der, step 84), deres skønnede størrelse,
    /// brugerens nyeste besked og hvor mange tokens prompten højst må fylde. Prompten må aldrig blive større end kontekstvinduet minus reserven til
    /// svaret: serveren skærer den ellers uden at sige det, og modellen mister instrukserne og spørgsmålet (step 82).
    /// </summary>
    private void PrepareBudget(AnswerRun run)
    {
        if (run.BudgetPrepared)
        {
            return;
        }

        run.BudgetPrepared = true;
        run.Definitions = run.SelectedDefinitions is { } selected ? [.. selected] : ToolDefinitions(run.Available);
        run.ToolTokens = run.NoTools ? 0 : PromptSize.EstimateTools(run.Definitions);
        run.LatestUserIndex = Math.Max(1, run.Messages.FindLastIndex(x => x.Role == ConversationRoles.User));
        if (ContextLength(run.Adapter, run.Selection) is int contextLength && contextLength > 0)
        {
            run.Budget = PromptSize.Budget(contextLength);
        }
    }

    /// <summary>
    /// Om et skjult kald (vurderingen og udkastene) kan være i kontekstvinduet med beskederne, funktionerne, skemaet og svaret (step 83). Serveren
    /// skar ellers vurderingen til halvdelen (step 82: altid 8.195 af 16.384 tokens), og modellen vurderede en besked, den ikke kunne se.
    /// </summary>
    private bool HiddenCallFits(AnswerRun run, List<AiChatMessageDto> messages, List<AiToolDefinitionDto> tools, JsonElement? schema, int maxTokens)
    {
        PrepareBudget(run);
        var contextLength = ContextLength(run.Adapter, run.Selection);
        if (run.Budget is null || contextLength is not > 0)
        {
            return true;
        }

        var tokens = PromptSize.EstimateTokens(messages, tools) + (schema is { } value ? PromptSize.EstimateText(value.GetRawText()) : 0) + maxTokens;
        return tokens <= contextLength.Value;
    }

    /// <summary>Gør prompten mindre, til den er inden for budgettet (PromptFit, step 83), og logger, hvad der blev gjort.</summary>
    private PromptFit.Outcome FitPrompt(AnswerRun run, bool offerTools, int budget)
    {
        var fit = PromptFit.Fit(run.Messages, offerTools ? run.ToolTokens : 0, budget, run.LatestUserIndex);
        run.LatestUserIndex -= fit.DroppedMessages;
        if (fit.ShrunkResults > 0 || fit.DroppedMessages > 0)
        {
            logger.LogInformation("Made the prompt smaller to fit the context window: {Shrunk} function results shortened and {Dropped} older messages left out, " +
                "about {EstimatedTokens} of {Budget} tokens", fit.ShrunkResults, fit.DroppedMessages, fit.Tokens, budget);
        }

        return fit;
    }

    /// <summary>
    /// Et funktionssvar til modellen (step 83): højst Tools:MaxResultChars og højst den plads, der er tilbage i budgettet med funktionerne, delt
    /// mellem rundens kald, der ikke er kørt endnu (callsLeft, med dette). Mindst PromptSize.MinResultChars. Uden budget som før.
    /// </summary>
    private static string ResultForModel(AnswerRun run, string result, int callsLeft)
    {
        var maxChars = run.Call.Settings.MaxResultChars;
        if (run.Budget is not { } budget)
        {
            return ToolResultText.ForModel(result, maxChars);
        }

        var free = budget - PromptSize.EstimateTokens(run.Messages, []) - run.ToolTokens;
        var share = Math.Max(0, free / Math.Max(1, callsLeft) - PromptSize.EstimateMessage(new AiChatMessageDto()));
        return PromptFit.Result(result, maxChars, share);
    }

    /// <summary>
    /// Kører kaldene i en runde (eller dem, samtalen selv laver, step 68) med tilladelser og bekræftelse og lægger resultaterne til beskederne.
    /// Skifter et kald samtalens projekt, kommer ProjectChanged lige efter resultatet (step 67).
    /// </summary>
    private async IAsyncEnumerable<ConversationEventDto> RunCallsAsync(AnswerRun run, List<AiToolCallDto> calls,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var offered = run.Call.Tools.Select(x => new ToolCallName.Offered(x.Function.Name, x.Tool.Source)).ToList();
        if (run.ToolsSelected)
        {
            offered.Add(new ToolCallName.Offered(ToolSelection.FindFunctionsName, null));
        }

        foreach (var toolCall in calls)
        {
            // Et MCP-værktøj kaldt uden serverens præfiks får sit rigtige navn, også i historikken (ToolCallName).
            toolCall.Name = ToolCallName.Resolve(offered, toolCall.Name);
            if (run.ReminderRequest is not null && toolCall.Name == ReminderCreatingTool.FunctionName)
            {
                // Step 94: »om en time« er minutter, og klokkeslættet er det, brugeren sagde. Den lille model regnede dem forkert ud.
                toolCall.Arguments = ReminderTask.CorrectArguments(toolCall.Arguments, run.ReminderRequest);
            }

            if (run.ToolsSelected && toolCall.Name == ToolSelection.FindFunctionsName)
            {
                // find_functions (step 84) køres af samtalen selv: den finder funktioner og sender dem med fra næste runde.
                var findRecord = new ToolCallRecordDto
                {
                    CallId = toolCall.Id,
                    Name = toolCall.Name,
                    ToolName = ToolSelection.FindFunctionsName,
                    DisplayName = ToolSelection.FindFunctionsDisplayName,
                    Effect = ToolEffect.Read,
                    Arguments = toolCall.Arguments
                };
                yield return new ConversationEventDto { Kind = ConversationEventKind.ToolCall, AssistantMessageId = run.AnswerId, ToolCall = findRecord };
                var found = run.Records.Count < run.Call.Settings.MaxCallsPerAnswer
                    ? ResultForModel(run, FindFunctions(run, toolCall, findRecord), calls.Count - calls.IndexOf(toolCall))
                    : Refuse(findRecord, "Loftet for værktøjskald i et svar er nået. Svar med det, du har.");
                run.Records.Add(findRecord);
                yield return new ConversationEventDto { Kind = ConversationEventKind.ToolResult, AssistantMessageId = run.AnswerId, ToolCall = findRecord };
                run.Messages.Add(new AiChatMessageDto { Role = ConversationRoles.Tool, Content = found, ToolCallId = findRecord.CallId, ToolName = findRecord.Name });
                continue;
            }

            var record = await NewRecordAsync(toolCall, cancellationToken);
            yield return new ConversationEventDto { Kind = ConversationEventKind.ToolCall, AssistantMessageId = run.AnswerId, ToolCall = record };

            var result = run.Records.Count < run.Call.Settings.MaxCallsPerAnswer
                ? ResultForModel(run, await ExecuteToolCallAsync(run.Call, toolCall, record, cancellationToken), calls.Count - calls.IndexOf(toolCall))
                : Refuse(record, "Loftet for værktøjskald i et svar er nået. Svar med det, du har.");
            run.Records.Add(record);
            yield return new ConversationEventDto { Kind = ConversationEventKind.ToolResult, AssistantMessageId = run.AnswerId, ToolCall = record };
            if (await ProjectChangeAsync(run, record, cancellationToken) is { } projectChanged)
            {
                yield return projectChanged;
            }

            run.Messages.Add(new AiChatMessageDto { Role = ConversationRoles.Tool, Content = result, ToolCallId = record.CallId, ToolName = record.Name });
        }
    }
}
