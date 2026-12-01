namespace api.Services.Mail.Dtos.Common;

/// <summary>
/// Forbindelsen til postkassen, som gives med ved hvert kald (connections.md): IMAP og SMTP med samme brugernavn og adgangskode. Adgangskoden er
/// dekrypteret og må aldrig logges eller stå i en fejlbesked.
/// </summary>
public class MailConnectionDto
{
    public string Address { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? Password { get; set; }
    public MailServerDto Imap { get; set; } = new();
    public MailServerDto Smtp { get; set; } = new();
    public int TimeoutSeconds { get; set; } = 30;
}
