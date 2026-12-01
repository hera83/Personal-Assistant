using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Meetings;

/// <summary>En note fra formularen på mødet eller som JSON fra optagelsen (js/meeting.js).</summary>
public class AddNoteMeetingsViewModel
{
    [Required(ErrorMessage = "Skriv noten.")]
    [StringLength(2000, ErrorMessage = "Noten må højst være {1} tegn.")]
    [Display(Name = "Note")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Tidspunktet i optagelsen (ms), som browseren kender det.</summary>
    [Range(0, long.MaxValue)]
    public long? AtMs { get; set; }
}
