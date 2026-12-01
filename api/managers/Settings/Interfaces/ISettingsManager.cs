using api.Managers.Settings.Dtos;
using api.Repositories.UserSettings.Dtos;

namespace api.Managers.Settings.Interfaces;

/// <summary>Brugerens indstillinger og assistentens billede (siden Indstillinger i web).</summary>
public interface ISettingsManager
{
    Task<SettingsDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer indstillingerne. Navnet og aktiveringsordet trimmes, og et aktiveringsord, der er tomt eller det samme som navnet, gemmes som null.</summary>
    Task<SettingsDto> SaveAsync(Guid userId, SaveUserSettingDto dto, CancellationToken cancellationToken = default);

    /// <summary>Tjekker størrelse, endelse og indhold (files.md regel 8) og gemmer billedet, som erstatter et tidligere.</summary>
    Task<SetAvatarResultDto> SetAvatarAsync(Guid userId, UploadAvatarDto upload, CancellationToken cancellationToken = default);
}
