namespace api.Data.Models;

/// <summary>
/// En mappe på postkassens IMAP-server, der overvåges (step 20), med hvor langt hentningen er nået. UIDVALIDITY 0 betyder, at mappen ikke er
/// hentet endnu. Skifter serveren UIDVALIDITY, er mappens UID'er nye, og mappen hentes forfra. Ejes af postkassen.
/// </summary>
public class MailboxFolder : EntityBase
{
    public Guid MailboxId { get; set; }

    /// <summary>Mappens fulde navn på serveren, fx "INBOX".</summary>
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public long UidValidity { get; set; }

    /// <summary>Det højeste UID, der er hentet. Nye mails har et højere.</summary>
    public long LastUid { get; set; }

    public DateTime? LastSyncedAt { get; set; }
}
