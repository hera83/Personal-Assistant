namespace api.Managers.Settings.Dtos;

public enum SetAvatarOutcome
{
    Success,

    /// <summary>Ingen fil eller en tom fil.</summary>
    Empty,

    /// <summary>Større end SettingsManager.MaxAvatarBytes.</summary>
    TooLarge,

    /// <summary>Ikke PNG, JPEG eller WebP, eller endelsen passer ikke med indholdet.</summary>
    InvalidType
}
