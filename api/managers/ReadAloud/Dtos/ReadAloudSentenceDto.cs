namespace api.Managers.ReadAloud.Dtos;

/// <summary>Én sætning, der læses op (step 56): teksten, som den siges, og pausen efter den, fx efter en overskrift.</summary>
public class ReadAloudSentenceDto
{
    public string Text { get; set; } = string.Empty;

    /// <summary>Stilhed efter sætningen i millisekunder.</summary>
    public int PauseAfterMs { get; set; }

    /// <summary>Sætningen er en overskrift. Bruges, når oplæsningen skal starte ved en bestemt overskrift.</summary>
    public bool IsHeading { get; set; }
}
