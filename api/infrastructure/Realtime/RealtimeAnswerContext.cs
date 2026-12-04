namespace api.Infrastructure.Realtime;

/// <summary>
/// Det svar på realtidskanalen, der kører i dette scope (step 56). RealtimeController sætter det, lige efter scopet til et svar er oprettet, så et
/// værktøj i samme scope (Læs dokument op) kan nå forbindelsens oplæsning. Uden realtidskanal (fx et svar i et møde) er ReadAloud null.
/// </summary>
public sealed class RealtimeAnswerContext
{
    /// <summary>Forbindelsens oplæsning, eller null uden realtidskanal.</summary>
    public ReadAloudSession? ReadAloud { get; private set; }

    /// <summary>Svaret, så oplæsningen kan vente på det.</summary>
    public object? AnswerKey { get; private set; }

    /// <summary>Svaret læses op. Så venter en oplæsning, svaret starter eller fortsætter, til svaret er færdigt.</summary>
    public bool Speaks { get; private set; }

    /// <summary>Svaret, en oplæsning skal vente på: kun når svaret læses op.</summary>
    public object? HoldFor => Speaks ? AnswerKey : null;

    public void Set(ReadAloudSession readAloud, object answerKey, bool speaks)
    {
        ReadAloud = readAloud;
        AnswerKey = answerKey;
        Speaks = speaks;
    }
}
