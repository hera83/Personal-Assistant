using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Calendar;

public class GetOccurrencesCalendarRequestDto
{
    /// <summary>Perioden i UTC, højst 100 dage.</summary>
    [Required(ErrorMessage = "Angiv from.")]
    public DateTime? From { get; set; }

    [Required(ErrorMessage = "Angiv to.")]
    public DateTime? To { get; set; }
}
