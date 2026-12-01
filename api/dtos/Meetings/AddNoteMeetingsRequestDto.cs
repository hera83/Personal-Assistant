using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Meetings;

public class AddNoteMeetingsRequestDto
{
    [Required(ErrorMessage = "Skriv noten.")]
    [StringLength(2000, ErrorMessage = "Noten må højst være {1} tegn.")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Tidspunktet i optagelsen. Uden det bruges tidspunktet nu, mens der optages.</summary>
    [Range(0, long.MaxValue)]
    public long? AtMs { get; set; }
}
