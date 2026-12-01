namespace api.Services.Mail.Dtos.Smtp;

/// <summary>
/// En sendt mail: Message-ID uden &lt;&gt;, og om kopien kom i Sendt. SentFolderNote forklarer, hvorfor der ingen kopi er (fx ingen Sendt-mappe
/// eller en fejl fra IMAP-serveren). Mailen er sendt i begge tilfælde.
/// </summary>
public class SentMailDto
{
    public string MessageId { get; set; } = string.Empty;
    public bool SavedToSent { get; set; }
    public string? SentFolderNote { get; set; }
}
