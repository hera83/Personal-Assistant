namespace api.Data.Models;

/// <summary>En deltager i et møde. E-mailen bruges, når referatet deles (step 20).</summary>
public class MeetingParticipant : EntityBase
{
    public Guid MeetingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int Ordinal { get; set; }
}
