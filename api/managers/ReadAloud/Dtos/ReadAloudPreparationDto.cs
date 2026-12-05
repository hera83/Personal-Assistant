namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// Et dokument, der er gjort klar til oplæsning (step 56): filen, dens fulde sti og navn, sætningerne fra der, hvor oplæsningen starter, og
/// et skøn over, hvor lang tid den tager. Fra step 59 også dokumentets dele. Error er beskeden til modellen, når Outcome ikke er Success.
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

    public bool IsSuccess => Outcome == ReadAloudOutcome.Success;

    public static ReadAloudPreparationDto Fail(ReadAloudOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
