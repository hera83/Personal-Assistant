namespace api.Infrastructure.Realtime;

/// <summary>Én hændelse fra en oplæsning (step 56). Kind afgør, hvilke felter der bruges.</summary>
public sealed class ReadAloudEvent
{
    public const string Finished = "finished";
    public const string Stopped = "stopped";
    public const string Failed = "error";

    public const string Playing = "playing";
    public const string Paused = "paused";

    public ReadAloudEventKind Kind { get; init; }
    public Guid ReadId { get; init; }

    /// <summary>Start: dokumentet.</summary>
    public Guid FileId { get; init; }
    public string Path { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    /// <summary>Start: navnene på det, der springes over (step 60), fx "indholdsfortegnelsen" og "tabellerne".</summary>
    public IReadOnlyList<string> Skipping { get; init; } = [];

    /// <summary>Start og Progress: antallet af sætninger.</summary>
    public int Sentences { get; init; }

    /// <summary>Progress: sætningen, der læses nu (0-baseret, lig med antallet, der er læst færdig). AudioStart og AudioEnd: sætningen, lyden hører til.</summary>
    public int Index { get; init; }

    /// <summary>Progress: playing eller paused.</summary>
    public string State { get; init; } = Playing;

    /// <summary>Start og Progress: den del, der læses nu (step 61), eller null.</summary>
    public ReadAloudPart? Part { get; init; }

    /// <summary>Progress: brugeren sprang over (step 61). Lyden, browseren har i kø, hører til det, der er sprunget over, og smides væk.</summary>
    public bool Skipped { get; init; }

    /// <summary>End: finished, stopped eller error.</summary>
    public string Reason { get; init; } = Finished;

    /// <summary>End: forklaringen, når der var en fejl.</summary>
    public string? Message { get; init; }

    /// <summary>AudioStart: lydens samplerate.</summary>
    public int SampleRate { get; init; }

    /// <summary>Audio: PCM16 mono.</summary>
    public ReadOnlyMemory<byte> Audio { get; init; }
}
