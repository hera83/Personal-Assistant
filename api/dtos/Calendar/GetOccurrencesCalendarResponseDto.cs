namespace api.Dtos.Calendar;

/// <summary>Én forekomst af en aftale. Tiderne er UTC og datoerne dansk tid.</summary>
public class GetOccurrencesCalendarResponseDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsAllDay { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    /// <summary>Dagen, forekomsten begynder. En gentaget aftale aflyses på den dato.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Dagen, forekomsten slutter (med).</summary>
    public DateOnly LastDate { get; set; }

    public string Recurrence { get; set; } = string.Empty;
    public int? ReminderMinutes { get; set; }
    public string Source { get; set; } = string.Empty;
}
