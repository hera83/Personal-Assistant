namespace api.Dtos.Conversations;

/// <summary>En fil, brugeren vedhæftede beskeden.</summary>
public class ConversationAttachmentItemDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
