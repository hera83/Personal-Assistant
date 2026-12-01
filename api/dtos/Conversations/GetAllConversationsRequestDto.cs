using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Conversations;

public class GetAllConversationsRequestDto
{
    [Range(0, int.MaxValue)]
    public int Skip { get; set; }

    [Range(1, 100)]
    public int Take { get; set; } = 50;
}
