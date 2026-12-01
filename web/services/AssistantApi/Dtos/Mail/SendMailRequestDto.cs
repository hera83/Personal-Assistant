namespace web.Services.AssistantApi.Dtos.Mail;

/// <summary>En mail fra brugeren (Del). ReplyTo er brugerens egen e-mail, når mailen sendes fra Systemets afsender.</summary>
public class SendMailRequestDto
{
    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public List<Guid> DocumentFileIds { get; set; } = [];
    public string? ReplyTo { get; set; }
}
