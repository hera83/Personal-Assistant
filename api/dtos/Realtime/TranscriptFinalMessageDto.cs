namespace api.Dtos.Realtime;

/// <summary>Det, brugeren sagde i ytringen (svar på speech_end). Tom, når der ikke var tale, og så lytter klienten videre.</summary>
public class TranscriptFinalMessageDto
{
    public string Type { get; set; } = RealtimeMessageTypes.TranscriptFinal;
    public string Text { get; set; } = string.Empty;
    public int AudioMs { get; set; }
    public int DurationMs { get; set; }

    /// <summary>
    /// true, når en bekræftelse ventede, så ytringen var et svar på den og ikke bliver til en ny besked.
    /// </summary>
    public bool ForConfirmation { get; set; }

    /// <summary>Svaret på bekræftelsen: true for ja og false for nej. null, når ytringen ikke var et ja eller et nej.</summary>
    public bool? Confirmation { get; set; }

    /// <summary>
    /// Hvorfor Text er tom: too_short, no_speech, echo, not_danish, repeats eller credit (step 27). Klienten genoptager oplæsningen, den satte
    /// på pause, da brugeren begyndte at tale. null, når der er en tekst. Ældre klienter ignorerer feltet.
    /// </summary>
    public string? Reason { get; set; }
}
