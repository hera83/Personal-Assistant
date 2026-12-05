namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// En del af et dokument, der læses op (step 59): slags, titel, hvilke sætninger den dækker, og hvor stor den er. En tabel og en
/// indholdsfortegnelse ligger inde i det afsnit, de står i (Parent). Indeksene er sætningernes plads i listen, der læses op.
/// </summary>
public class ReadAloudPartDto
{
    public ReadAloudPartKind Kind { get; set; }

    /// <summary>Overskriften, tabellens titel, "Fodnoter" eller tom (teksten før den første overskrift og en tabel uden titel).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Den første sætning i delen.</summary>
    public int FirstSentence { get; set; }

    /// <summary>Den sidste sætning i delen. Oplæsningen fortsætter efter den, når delen springes over.</summary>
    public int LastSentence { get; set; }

    /// <summary>Rækker i en tabel, linjer i en indholdsfortegnelse, poster og noter i en kildeliste og sætninger i et afsnit og et bilag.</summary>
    public int Count { get; set; }

    /// <summary>Den del, delen ligger i (fx afsnittet med tabellen), eller null.</summary>
    public int? Parent { get; set; }
}
