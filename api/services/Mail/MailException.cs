using System.Net;

namespace api.Services.Mail;

/// <summary>
/// En fejl fra postkassens IMAP- eller SMTP-server oversat efter services.md regel 15 (systemer uden HTTP). GlobalExceptionHandler svarer med
/// StatusCode. Beskeden nævner felterne under Indstillinger → Postkasse, aldrig brugernavnets eller adgangskodens værdi (services.md regel 16).
/// </summary>
public class MailException(HttpStatusCode statusCode, string message) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
