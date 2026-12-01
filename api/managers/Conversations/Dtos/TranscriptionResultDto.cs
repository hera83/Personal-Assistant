namespace api.Managers.Conversations.Dtos;

/// <summary>Resultatet af tale ind for én ytring.</summary>
public class TranscriptionResultDto
{
    public TranscriptionOutcome Outcome { get; set; }

    /// <summary>Det, brugeren sagde. Tom, når Outcome ikke er Ok.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Lydens længde.</summary>
    public int AudioMs { get; set; }

    /// <summary>Tiden, tale ind tog.</summary>
    public int DurationMs { get; set; }

    public string? ModelName { get; set; }

    /// <summary>Svaret på en bekræftelse, når teksten er et ja eller et nej (SpeechConfirmation). null ellers.</summary>
    public bool? ConfirmationAnswer { get; set; }

    /// <summary>Hvorfor ytringen ikke blev en besked, når Outcome er Empty eller Filtered: <see cref="TranscriptionReasons"/>. null ved Ok.</summary>
    public string? Reason { get; set; }

    /// <summary>Det højeste udslag i lyden i dBFS (0 er fuldt udslag), før lyden jævnes ud. Kun til loggen.</summary>
    public double PeakDbfs { get; set; }
}
