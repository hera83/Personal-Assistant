using System.Net;
using System.Net.Sockets;
using api.Services.Mail.Dtos.Common;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace api.Services.Mail;

/// <summary>
/// Oversætter MailKit's, MimeKit's og netværkets exceptions til MailException efter services.md regel 15 for systemer uden HTTP. Alle
/// offentlige metoder i servicen og sessionen går herigennem, så oversættelsen sker ét sted. Beskederne nævner felterne under
/// Indstillinger → Postkasse og aldrig brugernavnets eller adgangskodens værdi. Ukendte exceptions (programmeringsfejl) oversættes ikke.
/// </summary>
internal static class MailErrors
{
    public const string SettingsPage = "Indstillinger → Postkasse";

    public static async Task<T> RunAsync<T>(string protocol, MailServerDto server, int timeoutSeconds, Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (MailException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (Translate(protocol, server, timeoutSeconds, ex) is { } translated)
        {
            throw translated;
        }
    }

    public static Task RunAsync(string protocol, MailServerDto server, int timeoutSeconds, Func<Task> action, CancellationToken cancellationToken) =>
        RunAsync<bool>(protocol, server, timeoutSeconds, async () =>
        {
            await action();
            return true;
        }, cancellationToken);

    /// <summary>Serveren svarede ikke, mens der blev forbundet (connect-timeoutet, connections.md regel 11), så beskeden nævner den grænse.</summary>
    public static MailException ConnectTimeout(string protocol, MailServerDto server, TimeSpan timeout) =>
        new(HttpStatusCode.GatewayTimeout,
            $"{protocol}-serveren {server.Host}:{server.Port} svarede ikke inden for {timeout.TotalSeconds:0} sekunder, da der blev forbundet. " +
            $"Tjek {protocol}-server og {protocol}-port under {SettingsPage}.");

    /// <summary>Den oversatte fejl, eller null for en ukendt exception, som skal blive til en 500 i GlobalExceptionHandler.</summary>
    public static MailException? Translate(string protocol, MailServerDto server, int timeoutSeconds, Exception ex)
    {
        var where = $"{protocol}-serveren {server.Host}:{server.Port}";
        return ex switch
        {
            AuthenticationException => new MailException(HttpStatusCode.BadGateway,
                $"{protocol}-serveren afviste login. Tjek Brugernavn og Adgangskode under {SettingsPage}."),
            SslHandshakeException => new MailException(HttpStatusCode.BadGateway,
                $"TLS-forbindelsen til {where} kunne ikke oprettes. Tjek {protocol}-port og Sikkerhed (SSL/TLS eller STARTTLS) under {SettingsPage}."),
            TimeoutException or OperationCanceledException => Timeout(where, protocol, timeoutSeconds),
            IOException { InnerException: SocketException { SocketErrorCode: SocketError.TimedOut } } => Timeout(where, protocol, timeoutSeconds),
            SocketException socket => new MailException(HttpStatusCode.BadGateway,
                $"Kunne ikke forbinde til {where}. Tjek {protocol}-server og {protocol}-port under {SettingsPage}. ({socket.Message})"),
            IOException io => new MailException(HttpStatusCode.BadGateway, $"Forbindelsen til {where} blev afbrudt: {io.Message}"),
            ServiceNotAuthenticatedException => new MailException(HttpStatusCode.BadGateway,
                $"{protocol}-serveren kræver login. Tjek Brugernavn og Adgangskode under {SettingsPage}."),
            ServiceNotConnectedException => new MailException(HttpStatusCode.BadGateway, $"Forbindelsen til {where} er lukket."),
            FolderNotFoundException folder => new MailException(HttpStatusCode.NotFound,
                $"Mappen »{folder.FolderName}« findes ikke på {protocol}-serveren. Tjek Mapper under {SettingsPage}."),
            MessageNotFoundException => new MailException(HttpStatusCode.NotFound, "Mailen findes ikke længere på serveren."),
            ImapCommandException command => new MailException(HttpStatusCode.BadGateway, $"IMAP-serveren svarede: {Clean(command.ResponseText)}"),
            ImapProtocolException protocolError => new MailException(HttpStatusCode.BadGateway, $"Uventet svar fra IMAP-serveren: {protocolError.Message}"),
            SmtpCommandException { ErrorCode: SmtpErrorCode.RecipientNotAccepted } recipient => new MailException(HttpStatusCode.BadRequest,
                $"SMTP-serveren afviste modtageren {recipient.Mailbox?.Address}: {Clean(recipient.ResponseText)}"),
            SmtpCommandException { ErrorCode: SmtpErrorCode.SenderNotAccepted } sender => new MailException(HttpStatusCode.BadGateway,
                $"SMTP-serveren afviste afsenderen {sender.Mailbox?.Address}. Adressen skal høre til postkassen (Adresse under {SettingsPage}): " +
                Clean(sender.ResponseText)),
            SmtpCommandException { ErrorCode: SmtpErrorCode.MessageNotAccepted } message => new MailException(HttpStatusCode.BadRequest,
                $"SMTP-serveren afviste mailen: {Clean(message.ResponseText)}"),
            SmtpCommandException command => new MailException(HttpStatusCode.BadGateway, $"SMTP-serveren svarede: {Clean(command.ResponseText)}"),
            SmtpProtocolException protocolError => new MailException(HttpStatusCode.BadGateway, $"Uventet svar fra SMTP-serveren: {protocolError.Message}"),
            ProtocolException protocolError => new MailException(HttpStatusCode.BadGateway, $"Uventet svar fra {where}: {protocolError.Message}"),
            CommandException command => new MailException(HttpStatusCode.BadGateway, $"{protocol}-serveren afviste kommandoen: {command.Message}"),
            NotSupportedException notSupported when notSupported.Source?.StartsWith("MailKit", StringComparison.Ordinal) == true =>
                new MailException(HttpStatusCode.BadGateway, $"{where} understøtter ikke det, der skulle bruges: {notSupported.Message}"),
            _ => null
        };
    }

    private static MailException Timeout(string where, string protocol, int timeoutSeconds) =>
        new(HttpStatusCode.GatewayTimeout,
            $"{where} svarede ikke inden for {timeoutSeconds} sekunder. Tjek {protocol}-server og {protocol}-port, eller hæv Timeout under {SettingsPage}.");

    private static string Clean(string? text) => string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
