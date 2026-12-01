namespace api.Tools.CalendarReading.Dtos;

/// <summary>Én forekomst af en aftale til modellen. Datoer og klokkeslæt er dansk tid.</summary>
public class CalendarEventItemDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>YYYY-MM-DD.</summary>
    public string Date { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;
    public bool AllDay { get; set; }

    /// <summary>HH:mm, kun for aftaler med klokkeslæt.</summary>
    public string? Start { get; set; }

    public string? End { get; set; }

    /// <summary>Den sidste dag, når aftalen varer flere dage.</summary>
    public string? LastDate { get; set; }

    public string? Location { get; set; }
    public string? Description { get; set; }

    /// <summary>none, daily, weekly, monthly eller yearly.</summary>
    public string Recurrence { get; set; } = string.Empty;

    public int? ReminderMinutes { get; set; }
}
