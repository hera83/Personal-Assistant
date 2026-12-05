namespace api.Managers.ReadAloud.Dtos;

/// <summary>Udfaldet, når et dokument gøres klar til oplæsning (step 56).</summary>
public enum ReadAloudOutcome
{
    Success,

    /// <summary>Filen findes ikke.</summary>
    NotFound,

    /// <summary>Filen er ikke et Markdown-dokument (fx en lydfil fra et møde).</summary>
    NotMarkdown,

    /// <summary>Der er intet at læse op i dokumentet.</summary>
    Empty,

    /// <summary>Ingen overskrift passer til den, oplæsningen skulle starte ved.</summary>
    HeadingNotFound,

    /// <summary>Rollen Tale ud er ikke sat, eller dens server er slået fra.</summary>
    NoSpeechOut,

    /// <summary>Brugeren skal først svare på, om noget skal springes over (step 60). Spørgsmålet står i Question.</summary>
    NeedsAnswer,

    /// <summary>
    /// Intet dokument hedder det, der blev bedt om, men nogen ligner (step 62). Suggestions har dem, og Question spørger brugeren, om det er et
    /// af dem.
    /// </summary>
    NeedsChoice
}
