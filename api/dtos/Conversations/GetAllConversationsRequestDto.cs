using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Conversations;

public class GetAllConversationsRequestDto
{
    [Range(0, int.MaxValue)]
    public int Skip { get; set; }

    [Range(1, 100)]
    public int Take { get; set; } = 50;

    /// <summary>Også samtaler i projekter (step 67). Standard false: siden Samtaler viser kun samtaler uden for projekter.</summary>
    public bool IncludeProjects { get; set; }
}
