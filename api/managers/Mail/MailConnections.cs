using api.Data.Models;
using api.Repositories.Mailboxes.Dtos;
using api.Services.Mail.Dtos.Common;

namespace api.Managers.Mail;

/// <summary>Postkassens forbindelse fra repositoriet til mail-servicen (ren hjælper), som både MailManager og ConnectionsManager bruger.</summary>
public static class MailConnections
{
    public static MailConnectionDto ToConnection(MailboxConnectionDto connection) => new()
    {
        Address = connection.Address,
        SenderName = connection.SenderName,
        UserName = connection.UserName,
        Password = connection.Password,
        Imap = new MailServerDto { Host = connection.ImapHost, Port = connection.ImapPort, Security = ToSecurity(connection.ImapSecurity) },
        Smtp = new MailServerDto { Host = connection.SmtpHost, Port = connection.SmtpPort, Security = ToSecurity(connection.SmtpSecurity) },
        TimeoutSeconds = connection.TimeoutSeconds
    };

    private static MailTransportSecurity ToSecurity(MailSecurity security) =>
        security == MailSecurity.StartTls ? MailTransportSecurity.StartTls : MailTransportSecurity.SslOnConnect;
}
