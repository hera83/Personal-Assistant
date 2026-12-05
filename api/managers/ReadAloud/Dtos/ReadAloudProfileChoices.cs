namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// Brugerens valg i oplæsningsprofilen (step 60): læs eller spring over pr. slags del. null betyder, at brugeren ikke er spurgt om den slags.
/// Afsnit spørges der aldrig om.
/// </summary>
public class ReadAloudProfileChoices
{
    public ReadAloudChoice? TableOfContents { get; set; }
    public ReadAloudChoice? Tables { get; set; }

    /// <summary>Kildelister, noter og fodnoter.</summary>
    public ReadAloudChoice? References { get; set; }

    public ReadAloudChoice? Appendices { get; set; }

    /// <summary>Hvornår brugeren sidst svarede (UTC).</summary>
    public DateTime? AnsweredAt { get; set; }
}
