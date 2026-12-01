namespace api.Services.Mail.Dtos.Common;

/// <summary>En server, servicen forbinder til: host, port og sikkerhed.</summary>
public class MailServerDto
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public MailTransportSecurity Security { get; set; }
}
