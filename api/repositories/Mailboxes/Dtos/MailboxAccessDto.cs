namespace api.Repositories.Mailboxes.Dtos;

/// <summary>Hvem der må bruge postkassen: ejeren læser og sender, og Systemets afsender sender systemets mails. Uden adgangskode og adresser.</summary>
public class MailboxAccessDto
{
    public Guid Id { get; set; }
    public string Address { get; set; } = string.Empty;
    public Guid? OwnerUserId { get; set; }
    public bool IsSystemSender { get; set; }
    public bool IsActive { get; set; }
}
