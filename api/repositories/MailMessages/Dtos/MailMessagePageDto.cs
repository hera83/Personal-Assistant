namespace api.Repositories.MailMessages.Dtos;

public class MailMessagePageDto
{
    public List<MailMessageListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
}
