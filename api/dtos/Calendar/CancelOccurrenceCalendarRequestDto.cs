using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Calendar;

public class CancelOccurrenceCalendarRequestDto
{
    /// <summary>Dagen (dansk tid), forekomsten begynder.</summary>
    [Required(ErrorMessage = "Vælg dagen, der skal aflyses.")]
    public DateOnly? Date { get; set; }
}
