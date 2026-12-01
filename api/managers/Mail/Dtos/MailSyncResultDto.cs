namespace api.Managers.Mail.Dtos;

/// <summary>Resultatet af en runde i overvågningen: hentede og fjernede mails, notifikationer, og en fejl fra serveren.</summary>
public class MailSyncResultDto
{
    /// <summary>Ingen aktiv postkasse med en ejer, så der blev ikke hentet noget.</summary>
    public bool Skipped { get; set; }

    public int Added { get; set; }
    public int Removed { get; set; }
    public int Notified { get; set; }
    public string? Error { get; set; }
}
