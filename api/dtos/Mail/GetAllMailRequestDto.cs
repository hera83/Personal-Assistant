using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Mail;

/// <summary>Listen eller søgningen (Query) i ejerens mails, de nyeste først.</summary>
public class GetAllMailRequestDto
{
    [Range(0, int.MaxValue)]
    public int Skip { get; set; }

    [Range(1, 100)]
    public int Take { get; set; } = 25;

    [StringLength(200)]
    public string? Query { get; set; }

    public bool UnreadOnly { get; set; }

    /// <summary>Kun mails modtaget fra tidspunktet (UTC).</summary>
    public DateTime? SinceUtc { get; set; }
}
