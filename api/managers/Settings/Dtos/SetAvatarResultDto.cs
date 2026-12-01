using api.Repositories.Avatars.Dtos;

namespace api.Managers.Settings.Dtos;

public class SetAvatarResultDto
{
    public SetAvatarOutcome Outcome { get; set; }

    /// <summary>Det gemte billede, når Outcome er Success.</summary>
    public AvatarDto? Avatar { get; set; }
}
