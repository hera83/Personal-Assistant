namespace api.Managers.ReadAloud.Dtos;

/// <summary>
/// Skabelonen for oplæsningsprofilen (step 60), "metafilen" for et dokument: dokumentets data, brugerens valg af, hvad der springes over, og
/// hvornår dokumentet sidst blev læst op. Gemmes som JSON i ReadAloudProfiles.Data (camelCase, slagsene og valgene som tekst, se
/// ReadAloudProfileTemplate). Template er skabelonens version, så en senere version kan læse den gamle.
/// </summary>
public class ReadAloudProfileData
{
    public const int CurrentTemplate = 1;

    public int Template { get; set; } = CurrentTemplate;

    public ReadAloudProfileDocument Document { get; set; } = new();

    public ReadAloudProfileChoices Choices { get; set; } = new();

    /// <summary>Hvornår dokumentet sidst blev læst op (UTC), eller null, når det kun er spurgt om.</summary>
    public DateTime? LastReadAt { get; set; }
}
