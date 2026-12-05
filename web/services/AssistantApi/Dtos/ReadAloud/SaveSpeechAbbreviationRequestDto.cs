namespace web.Services.AssistantApi.Dtos.ReadAloud;

/// <summary>Body til SpeechAbbreviations/Create og SpeechAbbreviations/Update/{id}.</summary>
public class SaveSpeechAbbreviationRequestDto
{
    public string Abbreviation { get; set; } = string.Empty;
    public string Expansion { get; set; } = string.Empty;
}
