namespace api.Repositories.Conversations.Dtos;

/// <summary>En samtale i et projekt med nye beskeder til projektbeskrivelsen (baggrundsjobbet i step 70, på tværs af brugere).</summary>
public class PendingProjectBriefDto
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public Guid ProjectId { get; set; }
    public DateTime LastMessageAt { get; set; }

    /// <summary>Den nyeste besked, jobbet har set i projektet, eller null. Kun beskederne efter bruges.</summary>
    public DateTime? BriefProcessedAt { get; set; }
}
