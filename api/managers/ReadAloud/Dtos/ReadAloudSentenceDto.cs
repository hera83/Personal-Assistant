namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// Én sætning, der læses op (step 56): teksten uden Markdown, det, stemmen siger (step 57), og pausen efter den, fx efter en overskrift.
/// </summary>
public class ReadAloudSentenceDto
{
    /// <summary>Teksten, som den står, uden Markdown. Bruges til overskrifter og ekko-filteret, fordi Tale ind skriver tal med cifre.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Det, stemmen siger: forkortelser skrevet ud, tal som ord og tegn som pauser (<c>SpeechNormalizer</c>).</summary>
    public string Spoken { get; set; } = string.Empty;

    /// <summary>Stilhed efter sætningen i millisekunder.</summary>
    public int PauseAfterMs { get; set; }

    /// <summary>Sætningen er en overskrift. Bruges, når oplæsningen skal starte ved en bestemt overskrift.</summary>
    public bool IsHeading { get; set; }

    /// <summary>Den inderste del, sætningen hører til (plads i <see cref="ReadAloudContentDto.Parts"/>), fx tabellen og ikke afsnittet med den (step 59).</summary>
    public int Part { get; set; }
}
