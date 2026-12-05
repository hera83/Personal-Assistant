namespace api.Repositories.SpeechAbbreviations.Dtos;

public class SaveSpeechAbbreviationResultDto
{
    public SaveSpeechAbbreviationOutcome Outcome { get; set; }

    /// <summary>Forkortelsen, når Outcome er Success.</summary>
    public SpeechAbbreviationDto? Abbreviation { get; set; }
}
