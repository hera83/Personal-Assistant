namespace api.Services.Mail.Dtos.Common;

/// <summary>Sikkerheden på forbindelsen. Der er ingen ukrypteret forbindelse, fordi adgangskoden ellers ville blive sendt i klartekst.</summary>
public enum MailTransportSecurity
{
    SslOnConnect,
    StartTls
}
