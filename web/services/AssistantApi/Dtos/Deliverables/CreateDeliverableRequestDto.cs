namespace web.Services.AssistantApi.Dtos.Deliverables;

public class CreateDeliverableRequestDto
{
    public string Kind { get; set; } = string.Empty;
    public Guid? MeetingId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? FolderId { get; set; }
    public string? FolderPath { get; set; }
    public string? Instructions { get; set; }
}
