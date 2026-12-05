namespace api.Repositories.SpeechAbbreviations.Dtos;

/// <summary>En brugers egen forkortelse til oplæsning.</summary>
public class SpeechAbbreviationDto
{
    public Guid Id { get; set; }
    public string Abbreviation { get; set; } = string.Empty;
    public string Expansion { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
