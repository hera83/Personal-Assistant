namespace web.Services.AssistantApi.Dtos.Mail;

public class MailListDto
{
    public List<MailListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
}
