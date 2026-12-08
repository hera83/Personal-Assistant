namespace api.Dtos.Realtime;

/// <summary>Beskedtyperne i realtidsprotokollen (api/.claude/CLAUDE.md, Realtidsprotokol).</summary>
public static class RealtimeMessageTypes
{
    // Klient → server
    public const string Ping = "ping";
    public const string Echo = "echo";
    public const string UserMessage = "user_message";
    public const string Cancel = "cancel";
    public const string WarmUp = "warmup";
    public const string ConfirmationResponse = "confirmation_response";

    // Klient → server, tale (protokol 2)
    public const string VoiceStart = "voice_start";
    public const string VoiceStop = "voice_stop";
    public const string SpeechStart = "speech_start";
    public const string SpeechEnd = "speech_end";
    public const string SpeechCancel = "speech_cancel";
    public const string Interrupt = "interrupt";

    // Server → klient
    public const string Hello = "hello";
    public const string Pong = "pong";
    public const string AssistantStart = "assistant_start";

    /// <summary>Samtalens projekt er skiftet under svaret (protokol 9, step 67).</summary>
    public const string ConversationProject = "conversation_project";
    public const string AssistantDelta = "assistant_delta";
    public const string AssistantDone = "assistant_done";

    /// <summary>Sprogmodellens server fejlede, før noget af svaret var vist, og assistenten prøver igen (protokol 10, step 87).</summary>
    public const string AssistantRetry = "assistant_retry";
    public const string Sources = "sources";
    public const string ToolCall = "tool_call";
    public const string ToolResult = "tool_result";
    public const string ConfirmationRequest = "confirmation_request";
    public const string Status = "status";
    public const string WarmUpStep = "warmup_step";
    public const string Error = "error";

    // Server → klient, tale (protokol 2)
    public const string VoiceStatus = "voice_status";
    public const string TranscriptFinal = "transcript_final";
    public const string AudioStart = "audio_start";
    public const string AudioEnd = "audio_end";
    public const string AudioError = "audio_error";

    // Møder (step 15, protokol version 3).
    public const string MeetingStart = "meeting_start";
    public const string MeetingPause = "meeting_pause";
    public const string MeetingResume = "meeting_resume";
    public const string MeetingStop = "meeting_stop";
    public const string MeetingStatus = "meeting_status";
    public const string MeetingSegment = "meeting_segment";
    public const string MeetingWake = "meeting_wake";

    // Forslag under møder (step 17, protokol version 4).
    public const string MeetingSuggestions = "meeting_suggestions";

    // Notifikationer (step 19, protokol version 5).
    public const string Notification = "notification";
    public const string NotificationCount = "notification_count";

    // Oplæsning af dokumenter (step 56, protokol version 7). Server → klient:
    public const string ReadAloudStart = "read_aloud_start";
    public const string ReadAloudProgress = "read_aloud_progress";
    public const string ReadAloudEnd = "read_aloud_end";

    // Klient → server:
    public const string ReadAloudControl = "read_aloud_control";
    public const string ReadAloudPlayed = "read_aloud_played";
}
