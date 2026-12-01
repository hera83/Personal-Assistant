namespace api.Repositories.MailMessages.Dtos;

/// <summary>En hentet mails id og UID i en mappe, til at finde mails, der er slettet på serveren.</summary>
public class MailMessageUidDto
{
    public Guid Id { get; set; }
    public long Uid { get; set; }
}
