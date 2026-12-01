namespace web.Services.AssistantApi.Dtos.Conversations;

/// <summary>En fil, brugeren vedhæftede beskeden.</summary>
public class ConversationAttachmentDto
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
