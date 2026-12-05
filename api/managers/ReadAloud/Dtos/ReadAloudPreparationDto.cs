namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// Et dokument, der er gjort klar til oplæsning (step 56): filen, dens fulde sti og navn, sætningerne fra der, hvor oplæsningen starter, og
/// et skøn over, hvor lang tid den tager. Fra step 59 også dokumentets dele. Error er beskeden til modellen, når Outcome ikke er Success.
/// Fra step 60 er det, der springes over, allerede taget ud af sætningerne, og NeedsAnswer har spørgsmålet til brugeren i Question.
/// Fra step 62 kan Path være bare navnet: et navn, der sikkert ligner, læses op (MatchedFrom), og ellers har NeedsChoice forslagene.
/// </summary>
public class ReadAloudPreparationDto
{
    public ReadAloudOutcome Outcome { get; set; }
    public string? Error { get; set; }

    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>Overskriften, oplæsningen starter ved, eller null fra begyndelsen.</summary>
    public string? StartHeading { get; set; }

    public List<ReadAloudSentenceDto> Sentences { get; set; } = [];

    /// <summary>Dokumentets dele fra der, hvor oplæsningen starter: afsnit, indholdsfortegnelsen, tabellerne, kilderne og bilagene (step 59).</summary>
    public List<ReadAloudPartDto> Parts { get; set; } = [];

    /// <summary>Skøn i hele minutter (mindst 1) ud fra antallet af ord og brugerens talehastighed.</summary>
    public int EstimatedMinutes { get; set; }

    /// <summary>NeedsAnswer: spørgsmålet, der kun nævner det, dokumentet har (step 60).</summary>
    public string? Question { get; set; }

    /// <summary>Det, der springes over, i bestemt form, fx "indholdsfortegnelsen" og "tabellerne" (step 60).</summary>
    public List<string> Skipping { get; set; } = [];

    /// <summary>Valget kom fra et svar, brugeren gav en tidligere gang, og ikke fra kaldet nu.</summary>
    public bool AnsweredBefore { get; set; }

    /// <summary>Det, der blev bedt om, når dokumentet blev fundet, fordi navnet ligner (step 62). null, når stien eller navnet passede.</summary>
    public string? MatchedFrom { get; set; }

    /// <summary>NeedsChoice: stierne til de dokumenter, der ligner, det bedste først (step 62).</summary>
    public List<string> Suggestions { get; set; } = [];

    public bool IsSuccess => Outcome == ReadAloudOutcome.Success;

    public static ReadAloudPreparationDto Fail(ReadAloudOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
