namespace api.Infrastructure.Realtime;

/// <summary>Én sætning i en oplæsning (step 56): teksten, der læses op, og stilheden efter den i millisekunder.</summary>
public sealed record ReadAloudSentence(string Text, int PauseAfterMs);
