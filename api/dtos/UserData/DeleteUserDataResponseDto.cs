namespace api.Dtos.UserData;

public class DeleteUserDataResponseDto
{
    public Guid UserId { get; set; }

    /// <summary>Antal slettede rækker og filer pr. område.</summary>
    public Dictionary<string, int> Deleted { get; set; } = [];
}
