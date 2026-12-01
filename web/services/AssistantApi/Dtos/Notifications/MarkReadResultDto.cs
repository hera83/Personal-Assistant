namespace web.Services.AssistantApi.Dtos.Notifications;

/// <summary>Notifikationen er læst: siden, den åbner, og antallet af ulæste bagefter.</summary>
public class MarkReadResultDto
{
    public Guid Id { get; set; }
    public string? Url { get; set; }
    public int UnreadCount { get; set; }
}
