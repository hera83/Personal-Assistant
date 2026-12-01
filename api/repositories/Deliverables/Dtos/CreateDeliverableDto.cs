using api.Data.Models;

namespace api.Repositories.Deliverables.Dtos;

public class CreateDeliverableDto
{
    public DeliverableKind Kind { get; set; }
    public Guid? MeetingId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid FolderId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? Instructions { get; set; }
}
