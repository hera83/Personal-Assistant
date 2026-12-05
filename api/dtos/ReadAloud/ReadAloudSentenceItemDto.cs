namespace api.Dtos.ReadAloud;

/// <summary>Én sætning: som den står, og som stemmen siger den.</summary>
public class ReadAloudSentenceItemDto
{
    /// <summary>Teksten uden Markdown, som den står.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Det, stemmen siger: forkortelser skrevet ud, tal som ord og tegn som pauser.</summary>
    public string Spoken { get; set; } = string.Empty;

    public bool IsHeading { get; set; }
}
