using api.Repositories.Avatars.Dtos;
using api.Repositories.UserSettings.Dtos;

namespace api.Managers.Settings.Dtos;

/// <summary>Brugerens indstillinger, assistentens billede og de stemmer, brugeren kan vælge.</summary>
public class SettingsDto
{
    public UserSettingDto Settings { get; set; } = new();
    public AvatarDto? Avatar { get; set; }

    /// <summary>Stemmerne, der kan vælges: de aktiverede stemmer på serveren til rollen Tale ud. Tom, når rollen ikke er sat.</summary>
    public List<string> Voices { get; set; } = [];

    /// <summary>Rollen Tale ud's stemme, som bruges, når brugeren ikke har valgt en. null, når rollen ikke er sat.</summary>
    public string? DefaultVoice { get; set; }

    /// <summary>Rollen Transskription har en model, så Transskribér igen kan bruges (step 16).</summary>
    public bool TranscriptionAvailable { get; set; }
}
