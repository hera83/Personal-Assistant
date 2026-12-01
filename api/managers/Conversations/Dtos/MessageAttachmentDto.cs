namespace api.Managers.Conversations.Dtos;

/// <summary>En fil, brugeren vedhæftede en besked. Den ligger i Dokumenthotel/Vedhæftninger.</summary>
public class MessageAttachmentDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
