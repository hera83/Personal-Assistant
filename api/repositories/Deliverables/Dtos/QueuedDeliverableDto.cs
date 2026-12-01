namespace api.Repositories.Deliverables.Dtos;

/// <summary>En leverance i kø til baggrundsjobbet.</summary>
public class QueuedDeliverableDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
}
