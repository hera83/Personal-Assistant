namespace api.Services.Mail.Dtos.Imap;

/// <summary>En mappe, der er åbnet: UIDVALIDITY, næste UID og antal mails.</summary>
public class MailFolderInfoDto
{
    public string Name { get; set; } = string.Empty;
    public long UidValidity { get; set; }
    public long UidNext { get; set; }
    public int Count { get; set; }
}
