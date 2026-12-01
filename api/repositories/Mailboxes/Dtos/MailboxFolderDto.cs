namespace api.Repositories.Mailboxes.Dtos;

/// <summary>En mappe, der overvåges, og hvor langt hentningen er nået. UidValidity 0: ikke hentet endnu.</summary>
public class MailboxFolderDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long UidValidity { get; set; }
    public long LastUid { get; set; }
    public DateTime? LastSyncedAt { get; set; }
}
