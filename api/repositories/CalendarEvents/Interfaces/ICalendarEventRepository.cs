using api.Repositories.CalendarEvents.Dtos;

namespace api.Repositories.CalendarEvents.Interfaces;

/// <summary>Brugernes kalendere: aftaler med gentagelser, aflysninger og påmindelser (step 21). Bruger-ejede (Documents/CalendarEvents.md).</summary>
public interface ICalendarEventRepository
{
    Task<CalendarEventDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Forekomsterne, der overlapper perioden (UTC), efter start. Aflyste forekomster er ikke med.</summary>
    Task<List<CalendarOccurrenceDto>> GetOccurrencesAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    Task<CalendarEventDto> CreateAsync(Guid userId, CreateCalendarEventDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter hele serien. null, når aftalen ikke findes.</summary>
    Task<CalendarEventDto?> UpdateAsync(Guid userId, Guid id, UpdateCalendarEventDto dto, CancellationToken cancellationToken = default);

    /// <summary>Aflyser forekomsten, der begynder på datoen (dansk tid), af en gentaget aftale.</summary>
    Task<CancelOccurrenceResult> CancelOccurrenceAsync(Guid userId, Guid id, DateOnly date, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Jobbet: forekomster på tværs af brugere, hvor tiden til påmindelsen er nået, men aftalen ikke er begyndt.</summary>
    Task<List<CalendarOccurrenceDto>> GetRemindersDueAsync(DateTime now, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
