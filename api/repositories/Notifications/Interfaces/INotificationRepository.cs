using api.Repositories.Notifications.Dtos;

namespace api.Repositories.Notifications.Interfaces;

public interface INotificationRepository
{
    /// <summary>Opretter notifikationen. false, når modtageren allerede har en med samme DedupeKey.</summary>
    Task<bool> CreateAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default);

    /// <summary>Brugerens notifikationer, nyeste først.</summary>
    Task<List<NotificationDto>> GetForUserAsync(Guid userId, int take, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>false, når notifikationen ikke findes eller ikke er brugerens. En læst forbliver læst.</summary>
    Task<NotificationDto?> MarkReadAsync(Guid userId, Guid id, DateTime readAt, CancellationToken cancellationToken = default);

    Task<int> MarkAllReadAsync(Guid userId, DateTime readAt, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: notifikationer, der ikke er sendt endnu, på tværs af brugere, ældste først (også dem til alle administratorer).</summary>
    Task<List<NotificationDto>> GetUndeliveredAsync(int take, CancellationToken cancellationToken = default);

    Task<bool> SetDeliveredAsync(Guid id, DateTime deliveredAt, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: sletter notifikationer, der er ældre end before.</summary>
    Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
