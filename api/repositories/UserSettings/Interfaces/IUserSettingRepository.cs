using api.Repositories.UserSettings.Dtos;

namespace api.Repositories.UserSettings.Interfaces;

public interface IUserSettingRepository
{
    /// <summary>Brugerens indstillinger, eller standardværdierne (UpdatedAt null), når brugeren ikke har gemt nogen. Skriver aldrig i databasen.</summary>
    Task<UserSettingDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Gemmer brugerens indstillinger. Rækken oprettes første gang.</summary>
    Task<UserSettingDto> SaveAsync(Guid userId, SaveUserSettingDto dto, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
