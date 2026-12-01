namespace api.Repositories.CalendarEvents.Dtos;

/// <summary>En ledig periode i kalenderen (UTC).</summary>
public class FreeSlotDto
{
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
}
