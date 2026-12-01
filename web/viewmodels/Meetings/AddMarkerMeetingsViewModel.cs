using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Meetings;

/// <summary>En markering som JSON fra optagelsen (js/meeting.js).</summary>
public class AddMarkerMeetingsViewModel
{
    [Required]
    [AllowedValues("decision", "task", ErrorMessage = "Vælg beslutning eller opgave.")]
    public string Kind { get; set; } = "decision";

    [Range(0, long.MaxValue)]
    public long? AtMs { get; set; }

    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    public string? Text { get; set; }
}
