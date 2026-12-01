namespace api.Infrastructure.Realtime;

/// <summary>Et svar eller en ytring, der er på vej til at blive et svar, på én realtidsforbindelse.</summary>
public sealed class AnswerTurn(CancellationTokenSource cancellation)
{
    internal CancellationTokenSource Cancellation { get; } = cancellation;

    /// <summary>Annulleres af Stop og af en nyere ytring med en gyldig tekst, og når forbindelsen lukker.</summary>
    public CancellationToken Token => Cancellation.Token;

    /// <summary>Opgaven, der kører svaret. Sættes lige efter, at den er startet.</summary>
    public Task Task { get; internal set; } = System.Threading.Tasks.Task.CompletedTask;

    internal bool Attached { get; set; }
}

/// <summary>
/// Alle svar og ytringer i gang på én forbindelse (step 27). Før var det kun det seneste: en ytring, der viste sig at være støj,
/// overtog pladsen, og Stop ramte støjen i stedet for det svar, der kørte. Nu stopper Stop alle, og en ny ytring stopper kun de ældre, når
/// dens tekst er gyldig. Tråd-sikker, fordi ytringerne transskriberes og besvares i hver sin opgave.
/// </summary>
public sealed class AnswerTurns : IDisposable
{
    private readonly Lock _lock = new();
    private readonly List<AnswerTurn> _turns = [];

    /// <summary>En ny tur. Task skal sættes med <see cref="Attach"/>, så snart opgaven er startet.</summary>
    public AnswerTurn Begin(CancellationToken connectionToken)
    {
        var turn = new AnswerTurn(CancellationTokenSource.CreateLinkedTokenSource(connectionToken));
        lock (_lock)
        {
            // Færdige ture ryddes her. Ingen andre har deres kilde, så den kan disposes.
            foreach (var done in _turns.Where(x => x.Attached && x.Task.IsCompleted).ToList())
            {
                _turns.Remove(done);
                done.Cancellation.Dispose();
            }

            _turns.Add(turn);
        }

        return turn;
    }

    public void Attach(AnswerTurn turn, Task task)
    {
        lock (_lock)
        {
            turn.Task = task;
            turn.Attached = true;
        }
    }

    /// <summary>Et svar eller en ytring er i gang (også en tur, der lige er begyndt). En skrevet besked afvises så med "optaget".</summary>
    public bool IsBusy
    {
        get
        {
            lock (_lock)
            {
                return _turns.Any(x => !x.Attached || !x.Task.IsCompleted);
            }
        }
    }

    /// <summary>Stop: annullerer alle ture i gang.</summary>
    public void CancelAll()
    {
        lock (_lock)
        {
            foreach (var turn in _turns)
            {
                turn.Cancellation.Cancel();
            }
        }
    }

    /// <summary>Annullerer alle ture, der er ældre end turn (en ny ytring med en gyldig tekst), og giver deres opgaver tilbage, så de kan afsluttes og gemmes.</summary>
    public IReadOnlyList<Task> CancelOlder(AnswerTurn turn)
    {
        lock (_lock)
        {
            var older = _turns.TakeWhile(x => x != turn).ToList();
            foreach (var other in older)
            {
                other.Cancellation.Cancel();
            }

            return older.Where(x => x.Attached).Select(x => x.Task).ToList();
        }
    }

    /// <summary>Opgaverne, der ikke er færdige, til at vente på, før forbindelsen lukkes.</summary>
    public Task[] Pending()
    {
        lock (_lock)
        {
            return _turns.Where(x => x.Attached).Select(x => x.Task).ToArray();
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var turn in _turns)
            {
                turn.Cancellation.Dispose();
            }

            _turns.Clear();
        }
    }
}
