using api.Repositories.Reminders.Dtos;

namespace api.Repositories.Reminders.Interfaces;

public interface IReminderRepository
{
    /// <summary>Brugerens påmindelser: de aktive efter tid og de færdige, nyeste først.</summary>
    Task<List<ReminderDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<ReminderDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<ReminderDto> CreateAsync(Guid userId, CreateReminderDto dto, CancellationToken cancellationToken = default);

    Task<ReminderDto?> UpdateAsync(Guid userId, Guid id, UpdateReminderDto dto, CancellationToken cancellationToken = default);

    /// <summary>Udsæt: næste gang er dueAt, og påmindelsen er aktiv igen. Gentagelsen regnes stadig fra første gang.</summary>
    Task<ReminderDto?> SnoozeAsync(Guid userId, Guid id, DateTime dueAt, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: aktive påmindelser, der skal komme nu, på tværs af brugere, ældste først.</summary>
    Task<List<ReminderDto>> GetDueAsync(DateTime now, int take, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: påmindelsen er kommet. Med nextDueAt kommer den igen, ellers er den færdig.</summary>
    Task<bool> MarkFiredAsync(Guid id, DateTime firedAt, DateTime? nextDueAt, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: sletter færdige påmindelser, der sidst kom før before.</summary>
    Task<int> DeleteDoneBeforeAsync(DateTime before, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
