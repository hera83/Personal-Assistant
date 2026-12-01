using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Meetings;

public class AddMarkerMeetingsRequestDto
{
    [Required]
    [AllowedValues("Decision", "Task", ErrorMessage = "Kind skal være Decision eller Task.")]
    public string Kind { get; set; } = "Decision";

    /// <summary>Tidspunktet i optagelsen. Uden det bruges tidspunktet nu, mens der optages.</summary>
    [Range(0, long.MaxValue)]
    public long? AtMs { get; set; }

    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string? Text { get; set; }
}
