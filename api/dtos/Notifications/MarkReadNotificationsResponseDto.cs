namespace api.Dtos.Notifications;

/// <summary>Notifikationen er læst: siden, den åbner, og antallet af ulæste bagefter.</summary>
public class MarkReadNotificationsResponseDto
{
    public Guid Id { get; set; }
    public string? Url { get; set; }
    public int UnreadCount { get; set; }
}
