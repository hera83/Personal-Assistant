using api.Repositories.NotificationSettings.Dtos;

namespace api.Repositories.NotificationSettings.Interfaces;

public interface INotificationSettingRepository
{
    /// <summary>Brugerens valg, eller standardværdierne (alle typer giver push, ingen stille timer). Skriver aldrig.</summary>
    Task<NotificationSettingDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<NotificationSettingDto> SaveAsync(Guid userId, SaveNotificationSettingDto dto, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
