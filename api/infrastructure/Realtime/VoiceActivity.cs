namespace api.Infrastructure.Realtime;

/// <summary>
/// Om en håndfri tale-samtale er i gang lige nu (singleton), så tunge baggrundsjob kan holde pause, mens nogen taler med assistenten
/// (fx resuméer og embeddings fra step 13, 16 og 25). En samtale er i gang fra voice_start til voice_stop, eller til forbindelsen lukkes.
/// Kun RealtimeController melder samtaler, svar i chatten og svar i møder. Baggrundsjobbene med en sprogmodel eller embeddings læser IsBusy
/// (step 88), søgningernes embeddings IsActive, og forslagene under mødet (step 17) IsAnswering.
/// </summary>
public sealed class VoiceActivity
{
    private int _sessions;
    private int _answers;
    private int _chatAnswers;
    private CancellationTokenSource _answerStarting = new();

    /// <summary>En tale-samtale eller et møde er i gang. Søgninger beregner ingen embedding imens, så tale aldrig venter på rollen Embeddings.</summary>
    public bool IsActive => Volatile.Read(ref _sessions) > 0;

    /// <summary>Assistenten svarer på sit navn i et møde lige nu (step 17). Forslagene under mødet venter imens.</summary>
    public bool IsAnswering => Volatile.Read(ref _answers) > 0;

    /// <summary>Assistenten svarer i chatten lige nu (step 88), også et svar, der læses op.</summary>
    public bool IsAnsweringChat => Volatile.Read(ref _chatAnswers) > 0;

    /// <summary>
    /// Brugeren venter på assistenten: en tale-samtale, et møde eller et svar i chatten (step 88). Baggrundsjobbene, der bruger en sprogmodel
    /// eller embeddings, starter ikke imens og stopper det, de er i gang med, så de ikke belaster AI-serveren, mens brugeren venter.
    /// </summary>
    public bool IsBusy => IsActive || IsAnsweringChat;

    /// <summary>
    /// Annulleres, når et svar i et møde begynder, så et kald til modellen med lav prioritet (forslagene under mødet) giver plads med det samme.
    /// Hent det, når kaldet starter: hvert svar annullerer det, der er givet ud indtil da.
    /// </summary>
    public CancellationToken AnswerStarting => Volatile.Read(ref _answerStarting).Token;

    /// <summary>Et svar i et møde begynder (step 17). Det slutter, når det, der returneres, bliver disposed (kun én gang).</summary>
    public IDisposable BeginAnswer()
    {
        Interlocked.Increment(ref _answers);

        // Den gamle kilde disposes ikke: andre kan stadig have dens token, og en kilde uden timer behøver det ikke.
        Interlocked.Exchange(ref _answerStarting, new CancellationTokenSource()).Cancel();
        return new Counter(() => Interlocked.Decrement(ref _answers));
    }

    /// <summary>Et svar i chatten begynder (step 88). Det slutter, når det, der returneres, bliver disposed (kun én gang).</summary>
    public IDisposable BeginChatAnswer()
    {
        Interlocked.Increment(ref _chatAnswers);
        return new Counter(() => Interlocked.Decrement(ref _chatAnswers));
    }

    public int Sessions => Volatile.Read(ref _sessions);

    /// <summary>En samtale begynder. Den slutter, når det, der returneres, bliver disposed (kun én gang).</summary>
    public IDisposable Begin()
    {
        Interlocked.Increment(ref _sessions);
        return new Counter(() => Interlocked.Decrement(ref _sessions));
    }

    /// <summary>Tæller ned, første gang den bliver disposed.</summary>
    private sealed class Counter(Action end) : IDisposable
    {
        private int _ended;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                end();
            }
        }
    }
}
