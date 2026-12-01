namespace api.Managers.Conversations.Dtos;

/// <summary>Værdierne i TranscriptionResultDto.Reason og feltet reason i transcript_final.</summary>
public static class TranscriptionReasons
{
    /// <summary>Lyden var for kort.</summary>
    public const string TooShort = "too_short";

    /// <summary>Modellen hørte ingen ord.</summary>
    public const string NoSpeech = "no_speech";

    /// <summary>Ekko af assistentens egen stemme (<see cref="SpeechEcho"/>).</summary>
    public const string Echo = "echo";

    /// <summary>Tekst på et andet sprog end dansk (<see cref="TranscriptGuard"/>).</summary>
    public const string NotDanish = "not_danish";

    /// <summary>En tekst, der gentager sig selv (<see cref="TranscriptGuard"/>).</summary>
    public const string Repeats = "repeats";

    /// <summary>Tekstning og tak for at se med (<see cref="TranscriptGuard"/>).</summary>
    public const string Credit = "credit";
}
