namespace web.Services.AssistantApi.Dtos.ReadAloud;

/// <summary>En indbygget forkortelse med alle dens stavemåder.</summary>
public class BuiltInSpeechAbbreviationDto
{
    public List<string> Abbreviations { get; set; } = [];
    public string Expansion { get; set; } = string.Empty;
}
