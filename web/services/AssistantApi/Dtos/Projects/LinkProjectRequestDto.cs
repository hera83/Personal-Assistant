namespace web.Services.AssistantApi.Dtos.Projects;

/// <summary>Projects/Link: præcis én samtale eller ét møde. ProjectId null fjerner tilknytningen.</summary>
public class LinkProjectRequestDto
{
    public Guid? ProjectId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? MeetingId { get; set; }
}
