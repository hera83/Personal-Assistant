using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace api.Services.Mail;

/// <summary>
/// Hvilke certifikater mail-servicen stoler på ud over systemets (singleton). I appen er der ingen, så kun certifikater, Windows eller Linux
/// stoler på, accepteres. Testene sætter certifikatet fra deres falske IMAP- og SMTP-servere, så servicen kan testes over TLS. Der er ingen
/// indstilling i appsettings, så valideringen kan ikke slås fra i drift.
/// </summary>
public class MailTlsOptions
{
    public X509Certificate2? TrustedCertificate { get; set; }

    internal void Apply(MailKit.MailService client)
    {
        var trusted = TrustedCertificate;
        if (trusted is null)
        {
            return;
        }

        client.ServerCertificateValidationCallback = (_, certificate, _, errors) =>
            errors == SslPolicyErrors.None ||
            certificate is not null && string.Equals(certificate.GetCertHashString(), trusted.GetCertHashString(), StringComparison.OrdinalIgnoreCase);
    }
}
