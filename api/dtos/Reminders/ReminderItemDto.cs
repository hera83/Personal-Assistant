namespace api.Dtos.Reminders;

/// <summary>En påmindelse. Tidspunkterne er UTC.</summary>
public class ReminderItemDto
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Næste gang (en færdig påmindelse: sidste gang).</summary>
    public DateTime DueAt { get; set; }

    /// <summary>None, Daily, Weekly eller Monthly.</summary>
    public string Recurrence { get; set; } = string.Empty;

    /// <summary>Active eller Done.</summary>
    public string Status { get; set; } = string.Empty;

    public DateTime? LastFiredAt { get; set; }

    /// <summary>User (oprettet på siden) eller Assistant (oprettet af assistenten).</summary>
    public string Source { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
