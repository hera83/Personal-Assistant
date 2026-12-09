using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Tools.Chart;
using api.Tools.Diagram;
using api.Tools.PeopleReading;
using api.Tools.Remembering;
using api.Tools.ReminderCreating;
using api.Tools;

namespace api.Managers.Conversations;

public partial class ConversationManager
{
    /// <summary>Titlen er begyndelsen af den første besked (bruges i historikken i step 13).</summary>
    private const int TitleLength = 80;

    private static readonly JsonSerializerOptions ToolJson = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public IAsyncEnumerable<ConversationEventDto> SendMessageAsync(Guid userId, Guid? conversationId, string text,
        IReadOnlyList<Guid>? attachmentIds = null,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync = null,
        VoiceOptionsDto? voice = null,
        Guid? projectId = null,
        CancellationToken cancellationToken = default) =>
        voice?.Speak == true
            ? SpeakAnswerAsync(userId, (confirm, token) => SendCoreAsync(userId, conversationId, text, attachmentIds, confirm, voice, projectId, token),
                confirmAsync, confirmByVoice: true, cancellationToken)
            : SendCoreAsync(userId, conversationId, text, attachmentIds, confirmAsync, voice, projectId, cancellationToken);

    /// <summary>Svaret uden oplæsning. ConversationManager.Speech.cs læser det op sætning for sætning, når voice.Speak er sat.</summary>
    private async IAsyncEnumerable<ConversationEventDto> SendCoreAsync(Guid userId, Guid? conversationId, string text,
        IReadOnlyList<Guid>? attachmentIds,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync,
        VoiceOptionsDto? voice,
        Guid? projectId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        text = text.Trim();
        var attachmentIdList = (attachmentIds ?? []).Distinct().ToList();
        var rejection = text.Length == 0 ? SendMessageRejection.Empty
            : text.Length > MaxMessageLength ? SendMessageRejection.TooLong
            : attachmentIdList.Count > MaxAttachments ? SendMessageRejection.TooManyAttachments
            : (SendMessageRejection?)null;
        if (rejection is not null)
        {
            yield return Rejected(rejection.Value);
            yield break;
        }

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Chat, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            yield return Rejected(selection is null ? SendMessageRejection.NoModel : SendMessageRejection.ServerInactive);
            yield break;
        }

        var newAttachments = await AttachmentsAsync(userId, attachmentIdList, cancellationToken);
        if (newAttachments is null)
        {
            yield return Rejected(SendMessageRejection.AttachmentNotFound);
            yield break;
        }

        // En ny samtale i et projekt (step 18). Projektet bruges kun, når samtalen startes.
        if (conversationId is null && projectId is { } newProject && await projects.GetByIdAsync(userId, newProject, cancellationToken) is null)
        {
            yield return Rejected(SendMessageRejection.ProjectNotFound);
            yield break;
        }

        // Navnet og Soul'en gemmes på samtalen, når den startes, så ændringer under Indstillinger gælder fra næste nye samtale.
        var assistantSettings = await userSettings.GetAsync(userId, cancellationToken);
        var conversation = conversationId is { } id
            ? await conversations.GetByIdAsync(userId, id, cancellationToken)
            : await conversations.CreateAsync(userId, new CreateConversationDto
            {
                Title = Title(text),
                AssistantName = assistantSettings.AssistantName,
                Soul = assistantSettings.Soul,

                // Uden Gem samtalehistorik er samtalen midlertidig: den vises ikke, kan ikke findes og slettes efter et døgn (step 13).
                IsTemporary = !assistantSettings.SaveConversationHistory,
                ProjectId = projectId
            }, cancellationToken);
        var userMessage = conversation is null ? null : await conversations.AddMessageAsync(userId, new CreateConversationMessageDto
        {
            ConversationId = conversation.Id,
            Role = ConversationRoles.User,
            Content = text,
            AttachmentsJson = newAttachments.Count > 0 ? JsonSerializer.Serialize(newAttachments, ToolJson) : null,
            Source = voice?.Spoken == true ? ConversationMessageSources.Voice : null
        }, cancellationToken);
        if (conversation is null || userMessage is null)
        {
            yield return Rejected(SendMessageRejection.ConversationNotFound);
            yield break;
        }

        var adapter = adapters.Get(selection.ServerType);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var thinking = model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true;

        // Værktøjer kun til modeller med evnen tools på servere, der kan sende dem (tools.md regel 9).
        var available = adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.Tools) &&
                        model?.Capabilities.Contains(AiModelCapabilities.Tools) == true
            ? await AvailableToolsAsync(userId, assistantSettings, cancellationToken)
            : [];
        var history = await conversations.GetMessagesAsync(userId, conversation.Id, cancellationToken);

        // "Prøv igen" efter et svar, der fejlede eller blev stoppet (step 89): svaret gentager brugerens oprindelige besked. Personerne, dokumenterne,
        // projektet, skriveopgaverne, embeddingen og vurderingen findes ud fra den, og prompten ender med den, så modellen ser opgaven og ikke "prøv igen".
        // Begge beskeder er gemt og vises. Værktøjskaldene fra de fejlede svar står stadig i historikken, så modellen ved, hvad der allerede er gjort.
        var retryOf = RetryRequest.Find(history, userMessage.Id);
        var taskText = retryOf?.Content.Trim() ?? text;
        var taskMessageId = retryOf?.Id ?? userMessage.Id;
        var promptHistory = retryOf is null ? history : RetryRequest.Through(history, retryOf.Id);
        if (retryOf is not null)
        {
            logger.LogInformation("The message asks to try again after an answer that failed or was stopped, so the answer repeats the original message");
        }

        // Projektet (step 18): navn, beskrivelse og noter i konteksten før brugerens besked, og afsnit fra projektets mappe først blandt kilderne.
        var project = await ProjectContextAsync(userId, conversation.ProjectId, selection.ContextLength, available, cancellationToken);

        // Projekter (step 68): beder beskeden om at arbejde på et projekt, kalder samtalen selv open_project (eller create_project efter et ja),
        // før modellen svarer, eller svaret er et fast spørgsmål (flere projekter ligner, eller intet hedder det). Kun med Åbn projekt.
        var projectRequest = await ProjectRequestPlanAsync(userId, taskText, PreviousAssistantText(history, taskMessageId), available, cancellationToken);

        // Step 71: beder beskeden i en samtale i et projekt om at skrive i projektbeskrivelsen eller tilføje en note, går den direkte til arbejde, og
        // skubbet siger, hvilken funktion der skal kaldes (WriteTask). Kun når funktionen er tilgængelig.
        var writeTask = project.Id is not null && !projectRequest.IsRequest
            ? WriteTask.For(taskText, available.Select(x => x.Function.Name).ToList())
            : null;

        // Step 93: »husk mig på …«, »mind mig om …« og »påmind mig …« er en rigtig påmindelse (create_reminder) med notifikation og push, aldrig hukommelsen.
        // remember er ikke med i det svar, så den lille model ikke kan vælge den: den var med i kernen af funktionerne og passede på ordet »husk«.
        // Før personregistret, så »husk mig på at ringe til Sofie kl. 15« er en påmindelse og ikke en oplysning om Sofie.
        // Step 94: har beskeden og samtalen ikke et tidspunkt, er svaret det faste spørgsmål ReminderTask.TimeQuestion uden et kald til modellen, og
        // svaret på det (»i morgen kl. 17«) bliver sammen med den oprindelige besked opgaven (målingen: modellen skrev »oprettet« uden et kald).
        var availableNames = available.Select(x => x.Function.Name).ToList();

        // Step 98: »tegn processen for at oprette en påmindelse som et flowdiagram« er en bøn om et procesdiagram og ikke om en påmindelse, så den går før
        // påmindelserne og personregistret (som ellers sagde »Hvornår skal jeg minde dig om det?«).
        // Step 100: også en rettelse af det diagram, det forrige svar viste (»Ret det, så der også er et trin …«), og »tegn det som et diagram« lige efter en
        // forklaring af en proces (ikke efter tal fra en funktion, det er et diagram over tal).
        var previousAssistantText = PreviousAssistantText(history, taskMessageId);
        var diagramAsked = writeTask is null && !projectRequest.IsRequest && availableNames.Contains(DiagramTool.FunctionName) &&
                           DiagramRequest.AsksInConversation(taskText, previousAssistantText, PreviousUserText(history, taskMessageId),
                               PreviousAnswerUsedTools(history, taskMessageId), PreviousAnswerShowedDiagram(history, taskMessageId));
        var reminderTimeQuestion = writeTask is null && !projectRequest.IsRequest && !diagramAsked && availableNames.Contains(ReminderCreatingTool.FunctionName) &&
                                   ReminderTask.NeedsTime(taskText, [..PreviousUserTexts(history, taskMessageId, 2), PreviousAssistantText(history, taskMessageId)])
            ? ReminderTask.TimeQuestion
            : null;
        var reminderText = ReminderTask.AnswerTo(PreviousAssistantText(history, taskMessageId), PreviousUserText(history, taskMessageId), taskText) ?? taskText;
        var reminderTask = writeTask is null && !projectRequest.IsRequest && !diagramAsked && reminderTimeQuestion is null
            ? ReminderTask.For(reminderText, availableNames)
            : null;
        if (reminderTask is not null)
        {
            writeTask = reminderTask;
            available = available.Where(x => x.Tool.Name != RememberTool.ToolName).ToList();
            logger.LogInformation("The message asks for a reminder, so the model gets the nudge for {Function} and not the memory function", reminderTask.Function);
        }

        // Step 79: beder beskeden om at gemme noget på en person (»gem at min datter går til håndbold«, »gem hendes id«), er det en skriveopgave og
        // aldrig en dokumentopgave, også når den nævner et dokument (»du skal ikke oprette et dokument, du skal gemme id'et på hendes
        // personregistrering«). Loggen 2026-12-08: »gem« sendte modellen til create_file.
        var personRequest = writeTask is null && !projectRequest.IsRequest && !diagramAsked
            ? await PersonWriteTaskAsync(userId, taskText, PreviousUserText(history, taskMessageId), assistantSettings, available, cancellationToken)
            : (Task: null, IsRequest: false);
        writeTask ??= personRequest.Task;

        // Dokumentopgaver (step 64): læs op, gem, eller en besked, der henviser til dokumenter eller nævner et ved navn. De går direkte til arbejde,
        // og titeltræet og de dokumenter, beskeden nævner, står i konteksten. Kun med dokumentværktøjerne.
        var documentTask = personRequest.IsRequest || reminderTask is not null
            ? DocumentTaskContext.None
            : await DocumentTaskContextAsync(userId, taskText, ReadAloudAnswerTo(history, taskMessageId, taskText), available,
                selection.ContextLength, project.Id is not null, cancellationToken);

        // Step 95: »vis det som et diagram« og »lav en graf over …«. Vis diagram kommer med blandt funktionerne, også med et lille kontekstvindue, og
        // skubbet siger, at tallene skal hentes og vises (ikke skrives i teksten). Vurderingen beholdes, så et manglende tidsrum stadig giver et spørgsmål.
        // Step 98: »tegn processen som et flowdiagram« er et procesdiagram og ikke tal. Det går før diagrammet over tal, og en bøn om begge dele (som næsten
        // aldrig sker) får procesdiagrammet. En dokumentopgave (»tegn processen i projektbeskrivelsen som et flow«) er også en bøn om et diagram: modellen skal
        // først læse dokumentet, og skubbet siger det.
        var diagramRequest = diagramAsked && writeTask is null && !personRequest.IsRequest && reminderTask is null;
        if (diagramRequest)
        {
            logger.LogInformation("The message asks for a process diagram, so the model gets {Function} and the nudge for it", DiagramTool.FunctionName);
        }

        var chartRequest = !diagramRequest && writeTask is null && !projectRequest.IsRequest && !personRequest.IsRequest && reminderTask is null && !documentTask.IsTask &&
                           availableNames.Contains(ChartTool.FunctionName) && ChartRequest.Asks(taskText);
        if (chartRequest)
        {
            logger.LogInformation("The message asks for a chart, so the model gets {Function} and the nudge for it", ChartTool.FunctionName);
        }

        // Afsnit fra dokumenterne hentes kun, når brugeren henviser til dokumenter eller filer i beskeden (step 43) eller nævner et dokument ved navn
        // (step 64), så assistenten ikke blander dem ind i svar, der ikke handler om dem. Ikke ved en oplæsning: afsnittene hjælper ikke med at starte
        // den, og små modeller læste udsnittet i svaret i stedet. Vedhæftede filer er altid med.
        var searchDocuments = assistantSettings.UseDocumentsInAnswers && !documentTask.ReadAloud &&
                              (DocumentReference.Refers(taskText) || documentTask.MentionsDocuments);

        // Beskedens embedding til den hybride søgning (step 25), én gang til både dokumenterne og hukommelsen.
        var vector = await QueryVectorAsync(taskText, voice?.Spoken != true && (searchDocuments || assistantSettings.LearningAndMemory), cancellationToken);

        // Vedhæftede filer og afsnit fra dokumenterne kommer med i konteksten før brugerens besked (ConversationManager.Documents.cs).
        var documents = await DocumentContextAsync(userId, taskText, ConversationAttachments(history), searchDocuments,
            selection.ContextLength, project.FolderIds, vector, cancellationToken);
        // Hukommelsen og tidligere samtaler (ConversationManager.Memory.cs). Oplæsningens instrukser står sidst i systembeskeden, hvor små modeller
        // følger dem bedst. Et kort svar som "Ja." og en dokumentopgave søger ikke i tidligere samtaler (step 65): "Ja." hentede en anden samtale
        // om en oplæsning ind, og en opgave om at gemme en indkøbsliste fik en anden samtales opgave med, som modellen gik i gang med.
        var memory = await MemoryContextAsync(userId, conversation.Id, taskText, assistantSettings, selection.ContextLength, vector,
            !documentTask.IsTask && !SmallTalk.IsShortReply(taskText, PreviousAssistantText(history, taskMessageId)), cancellationToken);
        // Personregistret (step 75): linjen om brugeren og kun de personer, beskeden (eller med "hun" og "han" den forrige besked) handler om,
        // også ud fra oplysninger, der betyder det samme som beskeden (step 76, samme vektor).
        var peopleContext = await PeopleContextAsync(userId, taskText, PreviousUserText(history, taskMessageId), vector, assistantSettings,
            selection.ContextLength, available.Any(x => x.Tool.Name == PeopleReadingTool.ToolName), cancellationToken);
        // Værktøjskald fra tidligere svar (step 36): modellen ved ellers ikke, hvad den har kaldt og fået at vide.
        var toolHistory = available.Count > 0 ? ToolHistoryContext(history, selection.ContextLength) : string.Empty;
        var context = ConversationPromptBuilder.BuildMessageContext(DateTimeOffset.Now, [memory, peopleContext, project.Text, documents.Text, documentTask.Text, toolHistory]);

        // Funktionerne (step 84): kan de ikke alle være i kontekstvinduet, vælges dem, opgaven har brug for, dem, samtalen har kaldt, alle fra en ekstern
        // server, hvis navn står i beskeden, personerne (de tekniske noter) eller projektet, dem med ord fra beskeden og så kernen, og modellen kan finde
        // resten med find_functions. Systembeskeden er den samme fra besked til besked, så serveren kan genbruge den med værktøjerne. Det, der skifter
        // (tidspunktet, hukommelsen, projektet og dokumenterne), står før brugerens nyeste besked (step 24).
        var tools = PlanTools(available, adapter, selection,
            find => ConversationPromptBuilder.BuildSystemPrompt(conversation.AssistantName ?? assistantSettings.AssistantName,
                conversation.Soul ?? assistantSettings.Soul, DateTimeOffset.Now, available.Select(x => x.Tool.DisplayName).Distinct().ToList(),
                spoken: voice?.Speak == true, memory: assistantSettings.LearningAndMemory, findFunctions: find),
            ConversationPromptBuilder.WithContext(context, taskText),
            new ToolSelection.Hints(TaskFunctions(writeTask, documentTask.IsTask, projectRequest.Call, project.Id is not null, chartRequest, diagramRequest), CalledFunctions(history), taskText,
                string.Join("\n", taskText, peopleContext, project.Text, memory)));
        var systemPrompt = tools.SystemPrompt;

        var hasExternalContent = conversation.HasExternalContent;
        if (documents.HasExternalContent && !hasExternalContent)
        {
            hasExternalContent = true;
            await conversations.MarkExternalContentAsync(userId, conversation.Id, cancellationToken);
        }

        // Funktionerne tæller med i budgettet (step 83): med 64 funktioner fylder de ca. 13.400 tokens, mere end resten af prompten.
        var prompt = ConversationPromptBuilder.Build(systemPrompt, promptHistory, selection.ContextLength, context, PromptSize.EstimateTools(tools.Definitions));
        var answer = await conversations.AddMessageAsync(userId, new CreateConversationMessageDto
        {
            ConversationId = conversation.Id,
            Role = ConversationRoles.Assistant,
            Status = ConversationMessageStatus.Streaming,
            ModelName = selection.ModelName,
            SourcesJson = documents.Sources.Count > 0 ? JsonSerializer.Serialize(documents.Sources, ToolJson) : null
        }, cancellationToken);
        if (answer is null)
        {
            // Samtalen blev slettet imens (fx sammen med brugerens data).
            yield return Rejected(SendMessageRejection.ConversationNotFound);
            yield break;
        }

        yield return new ConversationEventDto
        {
            Kind = ConversationEventKind.Started,
            ConversationId = conversation.Id,
            IsNewConversation = conversationId is null,
            UserMessageId = userMessage.Id,
            UserMessageCreatedAt = userMessage.CreatedAt,
            AssistantMessageId = answer.Id,
            AssistantMessageCreatedAt = answer.CreatedAt,
            ModelName = selection.ModelName,
            DroppedMessages = prompt.DroppedMessages,
            ProjectId = project.Id,
            ProjectName = project.Name
        };

        if (documents.Sources.Count > 0)
        {
            yield return new ConversationEventDto { Kind = ConversationEventKind.Sources, AssistantMessageId = answer.Id, Sources = documents.Sources };
        }

        var call = new ToolCallState(userId, conversation.Id, answer.Id, hasExternalContent, available, confirmAsync, ToolSettings.From(configuration))
        {
            ChartKind = chartRequest ? ChartRequest.RequestedKind(taskText) : null
        };
        var run = new AnswerRun(selection, adapter, thinking, available, call, prompt.Messages, answer.Id)
        {
            ProjectId = project.Id,
            SelectedDefinitions = tools.Selected ? tools.Definitions : null,
            ReminderRequest = reminderTask is not null ? reminderText : null
        };
        try
        {
            // Vurderingen (step 40): svar, spørg eller arbejd. Fejl fra serveren går videre og gemmer svaret som fejlet, som i et almindeligt svar.
            // En besked om et projekt springer vurderingen over (step 68): koden ved allerede, hvad der skal ske.
            var plan = projectRequest.IsRequest
                ? new AgentPlan(projectRequest.Reply is null ? AgentRoute.Work : AgentRoute.Ask, projectRequest.Reply ?? string.Empty, ExpectsCall: false)
                : reminderTimeQuestion is not null
                    ? new AgentPlan(AgentRoute.Ask, reminderTimeQuestion, ExpectsCall: false)
                    : await PlanAsync(run, taskText, history, taskMessageId, AgentSettings.From(configuration), documentTask.IsTask || writeTask is not null || diagramRequest, cancellationToken);
            if (plan.Route == AgentRoute.Ask)
            {
                // Et opklarende spørgsmål (eller et fast svar på en afslutning) er hele svaret: intet modelkald og ingen værktøjer, og næste besked fra
                // brugeren fortsætter opgaven.
                run.Content.Append(plan.Question);
                yield return DeltaEvent(answer.Id, plan.Question);
                run.Status = ConversationMessageStatus.Complete;
            }
            else
            {
                run.NoTools = plan.Route == AgentRoute.Answer;
                run.ExpectsCall = plan.Route == AgentRoute.Work && plan.ExpectsCall;
                if (projectRequest.Call is { } forced)
                {
                    // Brugeren bad om et projekt (step 68): samtalen åbner det selv, og dokumentopgavernes skub og sidste udveje gælder ikke.
                    run.ForcedCalls.Add(forced);
                }
                else if (writeTask is not null)
                {
                    // At skrive i projektet eller på en person går før dokumentopgaverne: »gem i projektbeskrivelsen, at …«, »gem en note om …« og »gem
                    // hendes id« skal ikke blive en ny fil.
                    logger.LogInformation("The message is a write task, so the model gets the nudge for {Function}", writeTask.Function);
                    run.WriteTask = writeTask;
                    run.ExpectedCallNudge = writeTask.Nudge;
                }
                else
                {
                    run.ExpectedCallNudge = diagramRequest ? ToolRoundGuard.DiagramTaskMessage
                        : chartRequest ? ToolRoundGuard.ChartTaskMessage
                        : documentTask.Nudge ?? ToolRoundGuard.ExpectedCallMessage;
                    run.ChartRequested = chartRequest;
                    run.DiagramRequested = diagramRequest;
                    run.DiagramHasMaterial = diagramRequest && !documentTask.IsTask &&
                                             DiagramRequest.HasMaterial(taskText, previousAssistantText, PreviousUserText(history, taskMessageId));
                    run.ReadsAloud = documentTask.ReadAloud;
                    run.ReadAloudPath = documentTask.ReadAloudPath;
                    run.NamesDocument = documentTask.MentionsDocuments;

                    // Step 71: i en samtale i et projekt bliver "Jeg har tilføjet … til projektbeskrivelsen" uden kaldet til opgaven. Ikke efter et
                    // spørgsmål ("Er noten tilføjet?"), hvor svaret kan handle om et tidligere kald.
                    run.WritesClaims = project.Id is not null && !documentTask.IsTask && !taskText.TrimEnd().EndsWith('?') &&
                                       !ProjectBriefTask.IsQuestionOrReadAloud(taskText);
                }
                await foreach (var answerEvent in RunModelAsync(run, cancellationToken))
                {
                    yield return answerEvent;
                }
            }
        }
        finally
        {
            if (run.Status == ConversationMessageStatus.Failed && cancellationToken.IsCancellationRequested)
            {
                run.Status = ConversationMessageStatus.Cancelled;
            }

            // Svaret gemmes altid med det, der nåede at komme, også når brugeren har stoppet det (derfor CancellationToken.None).
            await conversations.CompleteMessageAsync(userId, answer.Id, new CompleteConversationMessageDto
            {
                Content = run.Content.ToString(),
                Status = run.Status,
                PromptTokens = run.PromptTokens,
                CompletionTokens = run.CompletionTokens > 0 ? run.CompletionTokens : null,
                DurationMs = (int)run.Stopwatch.ElapsedMilliseconds,
                ToolCallsJson = run.Records.Count > 0 ? JsonSerializer.Serialize(run.Records, ToolJson) : null
            }, CancellationToken.None);
        }

        // Step 79 og 85: id'erne og funktionerne, svaret har brugt i eksterne funktioner, og brugerens forklaring gemmes som tekniske noter på den
        // person, beskeden handler om.
        await SaveTechnicalNotesAsync(userId, taskText, PreviousUserTexts(history, taskMessageId, MaxPreviousTexts), available, run.Records);

        // Et svar uden værktøjer brød serverens genbrug af prompten med værktøjerne. Den varmes op igen, mens brugeren læser svaret (step 40).
        if (run.NoTools)
        {
            PrimeToolsInBackground(run);
        }

        yield return new ConversationEventDto
        {
            Kind = ConversationEventKind.Done,
            ConversationId = conversation.Id,
            AssistantMessageId = answer.Id,
            Status = run.Status,
            PromptTokens = run.PromptTokens,
            CompletionTokens = run.CompletionTokens > 0 ? run.CompletionTokens : null,
            DurationMs = (int)run.Stopwatch.ElapsedMilliseconds
        };
    }

    private static ConversationEventDto Rejected(SendMessageRejection rejection) =>
        new() { Kind = ConversationEventKind.Rejected, Rejection = rejection };

    /// <summary>Begyndelsen af beskeden på én linje, afkortet ved et ord.</summary>
    private static string Title(string text)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= TitleLength)
        {
            return line;
        }

        var cut = line.LastIndexOf(' ', TitleLength);
        return (cut > TitleLength / 2 ? line[..cut] : line[..TitleLength]) + "…";
    }
}
