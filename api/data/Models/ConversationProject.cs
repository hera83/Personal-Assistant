namespace api.Data.Models;

/// <summary>
/// En samtales projekt (step 18). Tilknytningen står i sin egen tabel, så Conversations ikke skal bygges om, når den kommer og går i en
/// migration: SQLite bygger en tabel om for at tilføje en fremmednøgle eller slette en kolonne, og så forsvinder søgeindeksets triggere.
/// Rækken slettes med samtalen og med projektet.
/// </summary>
public class ConversationProject : EntityBase
{
    public Guid ConversationId { get; set; }
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Den nyeste besked, baggrundsjobbet har lagt i projektbeskrivelsen (step 70), eller null. Kun beskederne efter bruges næste gang.
    /// Et nyt projekt giver en ny række, så samtalen læses forfra til det nye projekt.
    /// </summary>
    public DateTime? BriefProcessedAt { get; set; }
}
