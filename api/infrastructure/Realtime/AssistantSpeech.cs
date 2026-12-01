namespace api.Infrastructure.Realtime;

/// <summary>
/// Det, assistenten har læst op på én realtidsforbindelse de seneste sekunder (step 27). Ekko-filteret (SpeechEcho) sammenligner en ytring,
/// der begyndte, mens assistenten talte, med teksten her. Sætningerne kommer fra oplæsningen, så det også er "Et øjeblik." og spørgsmålet,
/// der beder om en godkendelse. Tråd-sikker, fordi svaret og ytringerne kører i hver sin opgave.
/// </summary>
public sealed class AssistantSpeech(TimeProvider? clock = null)
{
    /// <summary>Så længe efter en sætning kan den stadig komme tilbage som ekko (oplæsningen er ofte længere end svaret tog at lave).</summary>
    public static readonly TimeSpan Memory = TimeSpan.FromSeconds(90);

    /// <summary>Højst så mange tegn gemmes. Ældre sætninger glemmes først.</summary>
    public const int MaxChars = 3000;

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly Lock _lock = new();
    private readonly Queue<(DateTimeOffset At, string Text)> _sentences = new();
    private int _chars;

    /// <summary>En sætning, der læses op nu.</summary>
    public void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        lock (_lock)
        {
            _sentences.Enqueue((_clock.GetUtcNow(), text));
            _chars += text.Length;
            Trim();
        }
    }

    /// <summary>Sætningerne fra de seneste 90 sekunder i rækkefølge. Tom, når intet er læst op.</summary>
    public string Recent()
    {
        lock (_lock)
        {
            Trim();
            return string.Join(' ', _sentences.Select(x => x.Text));
        }
    }

    private void Trim()
    {
        var oldest = _clock.GetUtcNow() - Memory;
        while (_sentences.Count > 0 && (_sentences.Peek().At < oldest || _chars > MaxChars))
        {
            _chars -= _sentences.Dequeue().Text.Length;
        }
    }
}
