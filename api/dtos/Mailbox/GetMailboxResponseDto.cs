namespace api.Dtos.Mailbox;

/// <summary>Postkassen, eller null, når den ikke er sat op.</summary>
public class GetMailboxResponseDto
{
    public MailboxItemDto? Mailbox { get; set; }
}
