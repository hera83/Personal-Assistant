namespace api.Repositories.SpeechAbbreviations.Dtos;

/// <summary>En ny eller rettet forkortelse. Mellemrum i forkortelsen fjernes ("f. eks." gemmes som "f.eks.").</summary>
public class SaveSpeechAbbreviationDto
{
    public string Abbreviation { get; set; } = string.Empty;
    public string Expansion { get; set; } = string.Empty;
}
