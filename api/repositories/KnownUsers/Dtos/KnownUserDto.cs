namespace api.Repositories.KnownUsers.Dtos;

public class KnownUserDto
{
    public Guid UserId { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime LastSeenAt { get; set; }
}
