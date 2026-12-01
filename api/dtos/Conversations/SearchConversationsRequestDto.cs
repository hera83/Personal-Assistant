using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Conversations;

public class SearchConversationsRequestDto
{
    [Required]
    [StringLength(500)]
    public string Query { get; set; } = string.Empty;

    [Range(1, 50)]
    public int Take { get; set; } = 20;
}
