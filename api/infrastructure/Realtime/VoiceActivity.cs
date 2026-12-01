namespace api.Infrastructure.Realtime;

/// <summary>
/// Om en håndfri tale-samtale er i gang lige nu (singleton), så tunge baggrundsjob kan holde pause, mens nogen taler med assistenten
/// (fx resuméer og embeddings fra step 13, 16 og 25). En samtale er i gang fra voice_start til voice_stop, eller til forbindelsen lukkes.
/// Kun RealtimeController melder samtaler og svar i møder. Baggrundsjob læser IsActive, og forslagene under mødet (step 17) IsAnswering.
/// </summary>
public sealed class VoiceActivity
{
    private int _sessions;
    private int _answers;
    private CancellationTokenSource _answerStarting = new();

    public bool IsActive => Volatile.Read(ref _sessions) > 0;

    /// <summary>Assistenten svarer på sit navn i et møde lige nu (step 17). Forslagene under mødet venter imens.</summary>
    public bool IsAnswering => Volatile.Read(ref _answers) > 0;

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
        return new Answer(this);
    }

    public int Sessions => Volatile.Read(ref _sessions);

    /// <summary>En samtale begynder. Den slutter, når det, der returneres, bliver disposed (kun én gang).</summary>
    public IDisposable Begin()
    {
        Interlocked.Increment(ref _sessions);
        return new Session(this);
    }

    private sealed class Answer(VoiceActivity owner) : IDisposable
    {
        private int _ended;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                Interlocked.Decrement(ref owner._answers);
            }
        }
    }

    private sealed class Session(VoiceActivity owner) : IDisposable
    {
        private int _ended;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                Interlocked.Decrement(ref owner._sessions);
            }
        }
    }
}
