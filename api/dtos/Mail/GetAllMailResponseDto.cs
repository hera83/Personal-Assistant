namespace api.Dtos.Mail;

public class GetAllMailResponseDto
{
    public List<MailListItemDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
}
