using api.Data.Models;
using api.Infrastructure.Realtime;
using api.Managers.Conversations;
using api.Managers.Conversations.Dtos;
using api.Managers.MeetingReports.Dtos;
using api.Managers.Meetings.Dtos;
using api.Repositories.Notifications.Dtos;
using api.Repositories.TranscriptSegments.Dtos;

namespace api.Dtos.Realtime;

public static class RealtimeMapper
{
    public static HelloMessageDto ToHelloMessageDto(int protocol, Guid userId) => new() { Protocol = protocol, UserId = userId };

    public static PongMessageDto ToPongMessageDto(string? id, DateTime serverTimeUtc) => new() { Id = id, ServerTimeUtc = serverTimeUtc };

    public static EchoMessageDto ToEchoMessageDto(string text) => new() { Text = text };

    /// <summary>En besked, der ikke kan læses (ugyldig JSON eller ukendt type).</summary>
    public static ErrorMessageDto ToErrorMessageDto(string message) =>
        new() { Status = StatusCodes.Status400BadRequest, Code = RealtimeErrorCodes.Invalid, Message = message };

    public static ErrorMessageDto ToBusyErrorMessageDto() => new()
    {
        Status = StatusCodes.Status409Conflict,
        Code = RealtimeErrorCodes.Busy,
        Message = "Assistenten svarer stadig. Stop svaret, eller vent, til det er færdigt.",
        ReplyTo = RealtimeMessageTypes.UserMessage
    };

    /// <summary>En hændelse fra samtalemotoren som besked til klienten.</summary>
    public static object ToRealtimeMessageDto(this ConversationEventDto conversationEvent) => conversationEvent.Kind switch
    {
        ConversationEventKind.Started => new AssistantStartMessageDto
        {
            ConversationId = conversationEvent.ConversationId ?? Guid.Empty,
            NewConversation = conversationEvent.IsNewConversation,
            UserMessageId = conversationEvent.UserMessageId ?? Guid.Empty,
            UserCreatedAt = conversationEvent.UserMessageCreatedAt ?? default,
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            CreatedAt = conversationEvent.AssistantMessageCreatedAt ?? default,
            Model = conversationEvent.ModelName ?? string.Empty,
            DroppedMessages = conversationEvent.DroppedMessages,
            ProjectId = conversationEvent.ProjectId,
            ProjectName = conversationEvent.ProjectName
        },
        ConversationEventKind.ProjectChanged => new ConversationProjectMessageDto
        {
            ConversationId = conversationEvent.ConversationId ?? Guid.Empty,
            MessageId = conversationEvent.AssistantMessageId,
            ProjectId = conversationEvent.ProjectId,
            ProjectName = conversationEvent.ProjectName
        },
        ConversationEventKind.Delta => new AssistantDeltaMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            Text = conversationEvent.Text ?? string.Empty
        },
        ConversationEventKind.Sources => new SourcesMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            Sources = (conversationEvent.Sources ?? []).Select(x => new SourceItemDto
            {
                Number = x.Number,
                FileId = x.FileId,
                FileName = x.FileName,
                Path = x.Path,
                Ordinal = x.Ordinal,
                Heading = x.Heading,
                Excerpt = x.Excerpt
            }).ToList()
        },
        ConversationEventKind.ToolCall => new ToolCallMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            CallId = conversationEvent.ToolCall!.CallId,
            Name = conversationEvent.ToolCall.Name,
            DisplayName = conversationEvent.ToolCall.DisplayName,
            Source = conversationEvent.ToolCall.Source,
            Effect = conversationEvent.ToolCall.Effect?.ToString(),
            Arguments = conversationEvent.ToolCall.Arguments
        },
        ConversationEventKind.ToolResult => new ToolResultMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            CallId = conversationEvent.ToolCall!.CallId,
            Ok = conversationEvent.ToolCall.Ok,
            Result = conversationEvent.ToolCall.Result,
            Error = conversationEvent.ToolCall.Error,
            Approved = conversationEvent.ToolCall.Approved,
            DurationMs = conversationEvent.ToolCall.DurationMs,
            Display = conversationEvent.ToolCall.Display
        },
        ConversationEventKind.Done => ToAssistantDoneMessageDto(conversationEvent.AssistantMessageId, conversationEvent.Status ?? ConversationMessageStatus.Complete,
            conversationEvent.PromptTokens, conversationEvent.CompletionTokens, conversationEvent.DurationMs),
        ConversationEventKind.AudioStart => new AudioStartMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId,
            SampleRate = conversationEvent.SampleRate ?? 0
        },
        ConversationEventKind.AudioEnd => new AudioEndMessageDto { MessageId = conversationEvent.AssistantMessageId },
        ConversationEventKind.AudioError => new AudioErrorMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId,
            Message = conversationEvent.Text ?? string.Empty
        },
        ConversationEventKind.Retrying => new AssistantRetryMessageDto
        {
            MessageId = conversationEvent.AssistantMessageId ?? Guid.Empty,
            Attempt = conversationEvent.Attempt ?? 1,
            MaxAttempts = conversationEvent.MaxAttempts ?? 1
        },
        ConversationEventKind.Audio => throw new InvalidOperationException("Lyd sendes som binære rammer og ikke som JSON."),
        _ => ToErrorMessageDto(conversationEvent.Rejection ?? SendMessageRejection.Empty)
    };

    public static TranscriptFinalMessageDto ToTranscriptFinalMessageDto(this TranscriptionResultDto result, bool forConfirmation = false) => new()
    {
        Text = result.Text,
        AudioMs = result.AudioMs,
        DurationMs = result.DurationMs,
        ForConfirmation = forConfirmation,
        Confirmation = forConfirmation ? result.ConfirmationAnswer : null,
        Reason = result.Outcome is TranscriptionOutcome.Empty or TranscriptionOutcome.Filtered ? result.Reason : null
    };

    /// <summary>Tale ind kan ikke bruges: rollen er ikke sat, eller dens server er slået fra.</summary>
    public static ErrorMessageDto ToSpeechUnavailableErrorMessageDto(TranscriptionOutcome outcome) => new()
    {
        Status = StatusCodes.Status503ServiceUnavailable,
        Code = RealtimeErrorCodes.SpeechUnavailable,
        Message = outcome == TranscriptionOutcome.ServerInactive
            ? "Serveren til Tale ind er slået fra. En administrator kan slå den til under Indstillinger → AI-servere."
            : "Tale ind er ikke sat op. En administrator skal vælge en model til rollen Tale ind under Indstillinger → Modelroller.",
        ReplyTo = RealtimeMessageTypes.SpeechEnd
    };

    public static VoiceStatusMessageDto ToVoiceStatusMessageDto(this VoiceWarmUpResultDto result, bool isAdmin) => new()
    {
        SpeechIn = ToVoiceRoleStatusDto(result.SpeechIn, isAdmin),
        SpeechOut = ToVoiceRoleStatusDto(result.SpeechOut, isAdmin),
        Chat = ToVoiceRoleStatusDto(result.Chat, isAdmin)
    };

    private static VoiceRoleStatusDto ToVoiceRoleStatusDto(WarmUpResultDto result, bool isAdmin) => new()
    {
        State = result.Outcome switch
        {
            WarmUpOutcome.NoModel => "no_model",
            WarmUpOutcome.ServerInactive => "server_inactive",
            WarmUpOutcome.Failed => "failed",
            _ => "ready"
        },
        Model = result.ModelName,
        LoadSeconds = result.Outcome == WarmUpOutcome.Ready ? result.Seconds : null,
        Detail = isAdmin ? result.Error : null
    };

    public static AssistantDoneMessageDto ToAssistantDoneMessageDto(Guid? messageId, ConversationMessageStatus status,
        int? promptTokens = null, int? completionTokens = null, int? durationMs = null) => new()
    {
        MessageId = messageId,
        Status = status.ToString().ToLowerInvariant(),
        PromptTokens = promptTokens,
        CompletionTokens = completionTokens,
        DurationMs = durationMs
    };

    /// <summary>Et forventet udfald fra samtalemotoren, fx ingen model eller en samtale, der ikke findes.</summary>
    public static ErrorMessageDto ToErrorMessageDto(SendMessageRejection rejection)
    {
        var (status, code, message) = rejection switch
        {
            SendMessageRejection.TooLong => (StatusCodes.Status400BadRequest, RealtimeErrorCodes.Invalid,
                $"Beskeden må højst være {ConversationManager.MaxMessageLength} tegn."),
            SendMessageRejection.ConversationNotFound => (StatusCodes.Status404NotFound, RealtimeErrorCodes.NotFound,
                "Samtalen findes ikke. Start en ny samtale."),
            SendMessageRejection.NoModel => (StatusCodes.Status503ServiceUnavailable, RealtimeErrorCodes.NoModel,
                "Assistenten har ingen sprogmodel endnu. En administrator skal vælge en model til rollen Samtale under Indstillinger → Modelroller."),
            SendMessageRejection.AttachmentNotFound => (StatusCodes.Status404NotFound, RealtimeErrorCodes.AttachmentNotFound,
                "En vedhæftet fil findes ikke længere. Vedhæft den igen."),
            SendMessageRejection.ProjectNotFound => (StatusCodes.Status404NotFound, RealtimeErrorCodes.NotFound,
                "Projektet findes ikke længere. Start samtalen uden projekt, eller vælg et andet projekt."),
            SendMessageRejection.TooManyAttachments => (StatusCodes.Status400BadRequest, RealtimeErrorCodes.Invalid,
                $"Der kan højst vedhæftes {ConversationManager.MaxAttachments} filer til en besked."),
            SendMessageRejection.ServerInactive => (StatusCodes.Status503ServiceUnavailable, RealtimeErrorCodes.ServerInactive,
                "Serveren bag sprogmodellen er slået fra. En administrator kan slå den til under Indstillinger → AI-servere."),
            _ => (StatusCodes.Status400BadRequest, RealtimeErrorCodes.Invalid, "Skriv en besked.")
        };
        return new ErrorMessageDto { Status = status, Code = code, Message = message, ReplyTo = RealtimeMessageTypes.UserMessage };
    }

    /// <summary>
    /// En fejl fra sprogmodellens server eller en uventet fejl. Beskeden har ingen interne detaljer, dem har Detail. fromServer: fejlen kom fra
    /// sprogmodellens server (AiServerException), så en 500 er serverens egen fejl (server_failed, step 87) og ikke en fejl i appen (unexpected).
    /// </summary>
    public static ErrorMessageDto ToErrorMessageDto(int status, string replyTo, Guid? messageId, string? detail, bool fromServer = false)
    {
        var (code, message) = status switch
        {
            StatusCodes.Status500InternalServerError when fromServer => (RealtimeErrorCodes.ServerFailed,
                "Sprogmodellens server fejlede undervejs. Prøv igen."),
            StatusCodes.Status404NotFound => (RealtimeErrorCodes.ModelMissing,
                "Sprogmodellen findes ikke på serveren. En administrator skal vælge en anden model til rollen Samtale."),
            StatusCodes.Status502BadGateway => (RealtimeErrorCodes.ServerUnavailable, "Sprogmodellens server svarer ikke. Prøv igen om lidt."),
            StatusCodes.Status503ServiceUnavailable => (RealtimeErrorCodes.ServerUnavailable, "Sprogmodellens server er optaget. Prøv igen om lidt."),
            StatusCodes.Status504GatewayTimeout => (RealtimeErrorCodes.Timeout, "Sprogmodellen svarede ikke i tide. Prøv igen om lidt."),
            StatusCodes.Status500InternalServerError => (RealtimeErrorCodes.Unexpected, "Der opstod en uventet fejl. Prøv igen."),
            _ => (RealtimeErrorCodes.ServerError, "Sprogmodellens server afviste forespørgslen.")
        };
        return new ErrorMessageDto { Status = status, Code = code, Message = message, Detail = detail, ReplyTo = replyTo, MessageId = messageId };
    }

    public static ConfirmationRequestMessageDto ToConfirmationRequestMessageDto(this ToolConfirmationDto request, TimeSpan timeout) => new()
    {
        MessageId = request.MessageId,
        CallId = request.CallId,
        Name = request.Name,
        DisplayName = request.DisplayName,
        Description = request.Description,
        Arguments = request.Arguments,
        TimeoutSeconds = (int)timeout.TotalSeconds
    };

    public static WarmUpStepMessageDto ToWarmUpStepMessageDto(this WarmUpStepDto step) => new()
    {
        Step = step.Step,
        State = step.State,
        Model = step.Model
    };

    public static StatusMessageDto ToStatusMessageDto(this WarmUpResultDto result) => new()
    {
        State = result.Outcome switch
        {
            WarmUpOutcome.NoModel => "no_model",
            WarmUpOutcome.ServerInactive => "server_inactive",
            _ => "ready"
        },
        Model = result.ModelName,
        LoadSeconds = result.Outcome == WarmUpOutcome.Ready ? result.Seconds : null
    };

    public static MeetingStatusMessageDto ToMeetingStatusMessageDto(Guid meetingId, string state, long durationMs, Guid? audioFileId = null,
        Guid? transcriptFileId = null) => new()
    {
        MeetingId = meetingId,
        State = state,
        DurationMs = durationMs,
        AudioFileId = audioFileId,
        TranscriptFileId = transcriptFileId
    };

    public static MeetingSegmentMessageDto ToMeetingSegmentMessageDto(this TranscriptSegmentDto segment) => new()
    {
        MeetingId = segment.MeetingId,
        SegmentId = segment.Id,
        StartMs = segment.StartMs,
        EndMs = segment.EndMs,
        Text = segment.Text,
        Speaker = segment.Speaker == TranscriptSpeaker.Assistant ? "assistant" : "participant"
    };

    public static MeetingWakeMessageDto ToMeetingWakeMessageDto(Guid meetingId, string question, long atMs) =>
        new() { MeetingId = meetingId, Question = question, AtMs = atMs };

    /// <summary>Forslagene fra et udtræk under mødet (step 17).</summary>
    public static MeetingSuggestionsMessageDto ToMeetingSuggestionsMessageDto(this LiveSuggestionBatchDto batch) => new()
    {
        MeetingId = batch.MeetingId,
        Suggestions = batch.Suggestions.Select(x => new MeetingSuggestionItemDto
        {
            Id = x.Id,
            Kind = x.Kind == LiveSuggestionKind.Task ? "task" : "decision",
            Text = x.Text,
            Assignee = x.Assignee,
            DueDate = x.DueDate,
            Decided = x.Decided,
            SourceMs = x.SourceMs,
            Status = x.Status.ToString().ToLowerInvariant()
        }).ToList()
    };

    /// <summary>Tale ind mangler under et møde: lyden optages stadig, men transskriberes ikke.</summary>
    public static ErrorMessageDto ToMeetingSpeechUnavailableErrorMessageDto(MeetingTranscriptionOutcome outcome) => new()
    {
        Status = StatusCodes.Status503ServiceUnavailable,
        Code = RealtimeErrorCodes.SpeechUnavailable,
        Message = (outcome == MeetingTranscriptionOutcome.ServerInactive
            ? "Serveren til Tale ind er slået fra."
            : "Tale ind er ikke sat op.") + " Lyden optages stadig, men den skrives ikke ned.",
        ReplyTo = RealtimeMessageTypes.MeetingStart
    };

    /// <summary>En ny notifikation og antallet af ulæste (step 19).</summary>
    public static NotificationMessageDto ToNotificationMessageDto(this NotificationDto notification, int unreadCount) => new()
    {
        Notification = new NotificationItemMessageDto
        {
            Id = notification.Id,
            Kind = notification.Kind.ToString(),
            Title = notification.Title,
            Body = notification.Body,
            Url = notification.Url,
            CreatedAt = notification.CreatedAt
        },
        UnreadCount = unreadCount
    };

    public static NotificationCountMessageDto ToNotificationCountMessageDto(int unreadCount) => new() { UnreadCount = unreadCount };

    /// <summary>En hændelse fra oplæsningen af et dokument som besked til klienten (step 56). Lyden sendes som binære rammer.</summary>
    public static object ToRealtimeMessageDto(this ReadAloudEvent readAloudEvent) => readAloudEvent.Kind switch
    {
        ReadAloudEventKind.Start => new ReadAloudStartMessageDto
        {
            ReadId = readAloudEvent.ReadId,
            FileId = readAloudEvent.FileId,
            Path = readAloudEvent.Path,
            Title = readAloudEvent.Name,
            Sentences = readAloudEvent.Sentences,
            Skipping = [.. readAloudEvent.Skipping],
            Part = readAloudEvent.Part?.ToReadAloudPartItemDto()
        },
        ReadAloudEventKind.Progress => new ReadAloudProgressMessageDto
        {
            ReadId = readAloudEvent.ReadId,
            Index = readAloudEvent.Index,
            Sentences = readAloudEvent.Sentences,
            State = readAloudEvent.State,
            Part = readAloudEvent.Part?.ToReadAloudPartItemDto(),
            Skipped = readAloudEvent.Skipped
        },
        ReadAloudEventKind.End => new ReadAloudEndMessageDto
        {
            ReadId = readAloudEvent.ReadId,
            Reason = readAloudEvent.Reason,
            Message = readAloudEvent.Message
        },
        ReadAloudEventKind.AudioStart => new AudioStartMessageDto
        {
            ReadId = readAloudEvent.ReadId,
            Index = readAloudEvent.Index,
            SampleRate = readAloudEvent.SampleRate
        },
        ReadAloudEventKind.AudioEnd => new AudioEndMessageDto { ReadId = readAloudEvent.ReadId, Index = readAloudEvent.Index },
        _ => throw new InvalidOperationException("Lyd sendes som binære rammer og ikke som JSON.")
    };

    public static ReadAloudPartItemDto ToReadAloudPartItemDto(this ReadAloudPart part) => new() { Kind = part.Kind, Title = part.Title };
}
