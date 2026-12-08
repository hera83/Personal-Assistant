using System.Runtime.CompilerServices;
using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.TranscriptSegments.Dtos;
using api.Tools.PeopleReading;
using api.Tools;

namespace api.Managers.Conversations;

/// <summary>
/// Svar i møder (step 15): når nogen siger assistentens navn, svarer den kort med tale ud fra mødet og transskriptionen og går tilbage
/// til at lytte. Svaret laves her og ikke af møde-manageren, fordi managers ikke kalder hinanden (managers.md regel 6). Det, deltagerne
/// siger, er indhold udefra, så alle værktøjer, der ændrer noget, skal godkendes (tools.md regel 11), og kun på skærmen: oplæsningen
/// siger, at handlingen skal godkendes på skærmen, og RealtimeController lader aldrig en ytring i et møde godkende noget. Svaret gemmes i
/// transskriptionen som assistentens afsnit.
/// </summary>
public partial class ConversationManager
{
    /// <summary>Systembeskeden til svar i møder. PrimeAsync bruger den samme, så serveren kan genbruge den (step 24).</summary>
    private static string MeetingSystemPrompt(string assistantName, string soul, List<AvailableTool> available, bool learningAndMemory,
        bool findFunctions = false) =>
        ConversationPromptBuilder.BuildSystemPrompt(assistantName, soul, DateTimeOffset.Now, available.Select(x => x.Tool.DisplayName).Distinct().ToList(),
            memory: learningAndMemory, findFunctions: findFunctions) + "\n\n" + ConversationPromptBuilder.MeetingInstructions + "\n\n" +
        ConversationPromptBuilder.SpokenInstructions;

    public IAsyncEnumerable<ConversationEventDto> AnswerInMeetingAsync(Guid userId, Guid meetingId, string question, long atMs,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync = null, CancellationToken cancellationToken = default) =>
        SpeakAnswerAsync(userId, (confirm, token) => MeetingAnswerAsync(userId, meetingId, question, atMs, confirm, token),
            confirmAsync, confirmByVoice: false, cancellationToken);

    private async IAsyncEnumerable<ConversationEventDto> MeetingAnswerAsync(Guid userId, Guid meetingId, string question, long atMs,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        question = question.Trim();
        if (question.Length == 0 || question.Length > MaxMessageLength)
        {
            yield return Rejected(question.Length == 0 ? SendMessageRejection.Empty : SendMessageRejection.TooLong);
            yield break;
        }

        var selection = await modelRoles.GetSelectionAsync(AiModelRoles.Chat, cancellationToken);
        if (selection is null || !selection.ServerIsActive)
        {
            yield return Rejected(selection is null ? SendMessageRejection.NoModel : SendMessageRejection.ServerInactive);
            yield break;
        }

        var meeting = await meetings.GetByIdAsync(userId, meetingId, cancellationToken);
        if (meeting is null)
        {
            yield return Rejected(SendMessageRejection.ConversationNotFound);
            yield break;
        }

        var settings = await userSettings.GetAsync(userId, cancellationToken);
        var adapter = adapters.Get(selection.ServerType);
        var model = await aiServerModels.GetByIdAsync(selection.AiServerModelId, cancellationToken);
        var available = adapter.CapabilitiesFor(selection.ServerCapabilities).HasFlag(AiServerCapabilities.Tools) &&
                        model?.Capabilities.Contains(AiModelCapabilities.Tools) == true
            ? await AvailableToolsAsync(userId, settings, cancellationToken)
            : [];
        var transcript = await transcriptSegments.GetForMeetingAsync(userId, meetingId, cancellationToken);
        // Uden embedding: svaret i mødet må ikke vente på rollen Embeddings (step 25).
        var memory = await MemoryContextAsync(userId, null, question, settings, selection.ContextLength, null, true, cancellationToken);
        var peopleContext = await PeopleContextAsync(userId, question, null, null, settings, selection.ContextLength,
            available.Any(x => x.Tool.Name == PeopleReadingTool.ToolName), cancellationToken);
        // Systembeskeden med mødets instrukser er den samme ved hvert svar, så serveren kan genbruge den med værktøjerne. Hukommelsen og
        // transskriptionen, der vokser under mødet, står før spørgsmålet (step 24).
        var meetingContext = ConversationPromptBuilder.BuildMeetingContext(meeting.Title, meeting.Participants.Select(x => x.Name).ToList(),
            transcript.Select(x => (x.StartMs, x.Speaker == TranscriptSpeaker.Assistant, x.Text)).ToList(), settings.AssistantName,
            ConversationPromptBuilder.MeetingBudgetChars(selection.ContextLength));
        var context = ConversationPromptBuilder.BuildMessageContext(DateTimeOffset.Now, [memory, peopleContext, meetingContext]);
        // Kan alle funktionerne ikke være der, vælges dem, mødet og spørgsmålet har brug for (step 84), som i en samtale.
        var tools = PlanTools(available, adapter, selection,
            find => MeetingSystemPrompt(settings.AssistantName, settings.Soul, available, settings.LearningAndMemory, find),
            ConversationPromptBuilder.WithContext(context, question),
            new ToolSelection.Hints(MeetingTaskFunctions, [], question, question + "\n" + peopleContext + "\n" + memory));
        var systemPrompt = tools.SystemPrompt;

        var answerId = Guid.CreateVersion7();
        yield return new ConversationEventDto
        {
            Kind = ConversationEventKind.Started,
            AssistantMessageId = answerId,
            AssistantMessageCreatedAt = DateTime.UtcNow,
            ModelName = selection.ModelName
        };

        var messages = new List<AiChatMessageDto>
        {
            new() { Role = ConversationRoles.System, Content = systemPrompt },
            new() { Role = ConversationRoles.User, Content = ConversationPromptBuilder.WithContext(context, question) }
        };
        var call = new ToolCallState(userId, Guid.Empty, answerId, hasExternalContent: true, available, confirmAsync, ToolSettings.From(configuration), meetingId);
        var run = new AnswerRun(selection, adapter, model?.Capabilities.Contains(AiModelCapabilities.Thinking) == true, available, call, messages, answerId)
        {
            SelectedDefinitions = tools.Selected ? tools.Definitions : null
        };
        try
        {
            await foreach (var answerEvent in RunModelAsync(run, cancellationToken))
            {
                yield return answerEvent;
            }
        }
        finally
        {
            if (run.Status == ConversationMessageStatus.Failed && cancellationToken.IsCancellationRequested)
            {
                run.Status = ConversationMessageStatus.Cancelled;
            }

            // Svaret står i transskriptionen, så referatet (step 16) og senere spørgsmål kan se det. Det, deltagerne sagde, logges ikke.
            var content = run.Content.ToString().Trim();
            if (content.Length > 0)
            {
                await transcriptSegments.AddAsync(userId, new CreateTranscriptSegmentDto
                {
                    MeetingId = meetingId,
                    StartMs = atMs,
                    EndMs = atMs,
                    Text = content,
                    Speaker = TranscriptSpeaker.Assistant
                }, CancellationToken.None);
            }

            logger.LogInformation("Answered in meeting {MeetingId}: {Status} in {DurationMs} ms", meetingId, run.Status, run.Stopwatch.ElapsedMilliseconds);
        }

        yield return new ConversationEventDto
        {
            Kind = ConversationEventKind.Done,
            AssistantMessageId = answerId,
            Status = run.Status,
            PromptTokens = run.PromptTokens,
            CompletionTokens = run.CompletionTokens > 0 ? run.CompletionTokens : null,
            DurationMs = (int)run.Stopwatch.ElapsedMilliseconds
        };
    }
}
