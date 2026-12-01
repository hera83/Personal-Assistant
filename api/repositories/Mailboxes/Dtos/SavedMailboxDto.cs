namespace api.Repositories.Mailboxes.Dtos;

/// <summary>
/// Resultatet af at gemme postkassen. SyncReset: ejeren, IMAP-serveren eller brugernavnet er skiftet, så alle mapper hentes forfra, og
/// manageren sletter de hentede mails. RemovedFolders: mapper, der ikke overvåges længere, hvis mails manageren sletter.
/// </summary>
public class SavedMailboxDto
{
    public MailboxDto Mailbox { get; set; } = new();
    public bool Created { get; set; }
    public bool SyncReset { get; set; }
    public List<string> RemovedFolders { get; set; } = [];
}
