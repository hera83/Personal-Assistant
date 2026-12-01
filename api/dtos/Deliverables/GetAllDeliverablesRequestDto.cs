namespace api.Dtos.Deliverables;

public class GetAllDeliverablesRequestDto
{
    /// <summary>Kun mødets leverancer. Tom = alle brugerens.</summary>
    public Guid? MeetingId { get; set; }
}
