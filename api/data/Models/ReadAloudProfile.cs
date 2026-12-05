namespace api.Data.Models;

/// <summary>
/// Oplæsningsprofilen for ét dokument og én bruger (step 60): dokumentets data og brugerens svar på, hvad der skal springes over, så
/// assistenten ikke spørger igen næste gang, det samme dokument læses op. Data er JSON efter den faste skabelon ReadAloudProfileData
/// (managers/ReadAloud/Dtos/), og ContentHash er SHA-256 af dokumentets tekst, da profilen sidst blev opdateret. Slettes med dokumentet
/// (cascade). En række og ikke en fil ved siden af dokumentet, fordi dokumenterne kun må være Markdown (step 54).
/// </summary>
public class ReadAloudProfile : EntityBase
{
    /// <summary>Grænsen for profilens JSON. Skabelonen har højst 200 dele med titler på højst 200 tegn.</summary>
    public const int MaxDataLength = 100_000;

    public Guid UserId { get; set; }
    public Guid DocumentFileId { get; set; }
    public DocumentFile? DocumentFile { get; set; }

    /// <summary>SHA-256 af dokumentets tekst som lowercase hex.</summary>
    public string ContentHash { get; set; } = string.Empty;

    /// <summary>ReadAloudProfileData som JSON.</summary>
    public string Data { get; set; } = string.Empty;
}
