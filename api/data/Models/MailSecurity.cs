namespace api.Data.Models;

/// <summary>Sikkerheden på forbindelsen til postkassens IMAP- og SMTP-server (step 20). Der er ingen forbindelse uden kryptering. Gemmes som tekst.</summary>
public enum MailSecurity
{
    /// <summary>SSL/TLS fra starten, fx IMAP på port 993 og SMTP på port 465.</summary>
    SslOnConnect,

    /// <summary>STARTTLS: forbindelsen starter ukrypteret og skifter til TLS, før der logges ind, fx SMTP på port 587.</summary>
    StartTls
}
