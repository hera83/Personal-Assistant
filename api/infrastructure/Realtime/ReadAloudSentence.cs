namespace api.Infrastructure.Realtime;

/// <summary>
/// Én sætning i en oplæsning (step 56): teksten, som den står, stilheden efter den i millisekunder og det, stemmen siger (step 57).
/// Uden <paramref name="Spoken"/> siger stemmen teksten.
/// </summary>
public sealed record ReadAloudSentence(string Text, int PauseAfterMs, string? Spoken = null)
{
    /// <summary>Det, der sendes til stemmen.</summary>
    public string ToSpeak => string.IsNullOrWhiteSpace(Spoken) ? Text : Spoken;
}
