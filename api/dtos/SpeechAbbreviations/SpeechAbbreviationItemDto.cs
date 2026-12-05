namespace api.Dtos.SpeechAbbreviations;

/// <summary>En af brugerens egne forkortelser til oplæsning.</summary>
public class SpeechAbbreviationItemDto
{
    public Guid Id { get; set; }

    /// <summary>Forkortelsen uden mellemrum.</summary>
    public string Abbreviation { get; set; } = string.Empty;

    /// <summary>Det, der siges i stedet.</summary>
    public string Expansion { get; set; } = string.Empty;

    /// <summary>Forkortelsen har kun store bogstaver ("EU") og passer derfor kun med store bogstaver.</summary>
    public bool MatchCase { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
