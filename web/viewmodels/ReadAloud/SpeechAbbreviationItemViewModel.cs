namespace web.ViewModels.ReadAloud;

/// <summary>En række i Mine forkortelser.</summary>
public class SpeechAbbreviationItemViewModel
{
    public Guid Id { get; set; }
    public string Abbreviation { get; set; } = string.Empty;
    public string Expansion { get; set; } = string.Empty;

    /// <summary>Kun store bogstaver: passer kun med store bogstaver.</summary>
    public bool MatchCase { get; set; }
}
