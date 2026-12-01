namespace api.Managers.UserData.Dtos;

public class DeletedUserDataDto
{
    public Guid UserId { get; set; }

    /// <summary>Antal slettede rækker og filer pr. område, fx "Conversations": 12.</summary>
    public Dictionary<string, int> Deleted { get; set; } = [];
}
