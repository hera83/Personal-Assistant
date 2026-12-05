namespace api.Data.Models;

/// <summary>
/// En brugers egen forkortelse til oplæsning (step 58), fx "pa" → "personaleafdelingen" eller "EU" → "E U". Går før de indbyggede, når
/// dokumenter og svar læses op. Unik pr. bruger uden forskel på store og små bogstaver.
/// </summary>
public class SpeechAbbreviation : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Forkortelsen uden mellemrum, som brugeren skrev den. Med kun store bogstaver passer den kun med store bogstaver.</summary>
    public string Abbreviation { get; set; } = string.Empty;

    /// <summary>Det, der siges i stedet.</summary>
    public string Expansion { get; set; } = string.Empty;
}
