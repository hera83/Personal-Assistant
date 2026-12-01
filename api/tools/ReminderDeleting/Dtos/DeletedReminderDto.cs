namespace api.Tools.ReminderDeleting.Dtos;

public class DeletedReminderDto
{
    public bool Deleted { get; set; }
    public string Text { get; set; } = string.Empty;
}
