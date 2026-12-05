namespace web.Services.AssistantApi.Dtos.ReadAloud;

/// <summary>En af brugerens egne forkortelser til oplæsning (api's SpeechAbbreviationsController, step 58).</summary>
public class SpeechAbbreviationDto
{
    public Guid Id { get; set; }
    public string Abbreviation { get; set; } = string.Empty;
    public string Expansion { get; set; } = string.Empty;

    /// <summary>Kun store bogstaver ("EU"): passer kun med store bogstaver.</summary>
    public bool MatchCase { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
