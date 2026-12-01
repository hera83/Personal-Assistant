namespace api.Data.Models;

/// <summary>
/// En bruger, api har set (step 19): id'et og om brugeren er administrator, som web sender det i x-user-role. Bruges til at dele
/// notifikationer til alle administratorer ud. api kender ellers ikke brugernes roller (brugerne ligger i web).
/// </summary>
public class KnownUser : EntityBase
{
    public Guid UserId { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime LastSeenAt { get; set; }
}
