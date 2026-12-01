namespace api.Dtos.Projects;

/// <summary>Knyt en samtale eller et møde (præcis ét af dem) til projektet, eller fjern tilknytningen med projectId null.</summary>
public class LinkProjectsRequestDto
{
    public Guid? ProjectId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? MeetingId { get; set; }
}
