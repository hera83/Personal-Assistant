namespace web.Services.AssistantApi.Dtos.Mailbox;

public class GetMailboxDto
{
    /// <summary>Postkassen, eller null, når den ikke er sat op.</summary>
    public MailboxDto? Mailbox { get; set; }
}
