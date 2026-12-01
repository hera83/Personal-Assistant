using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Logs;

public class SearchLogsRequestDto
{
    [StringLength(20)]
    public string? Level { get; set; }

    [StringLength(500)]
    public string? Text { get; set; }

    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 500)]
    public int PageSize { get; set; } = 50;
}
