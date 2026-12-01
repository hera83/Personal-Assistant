using web.Services.AssistantApi.Dtos.Calendar;
using web.Services.AssistantApi.Dtos.Common;

namespace web.Services.AssistantApi;

/// <summary>Kalenderen (api's CalendarController, step 21): forekomsterne i en periode, én aftale, oprettelse, rettelse, aflysning af én gang og sletning.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<CalendarOccurrenceDto>>> GetCalendarOccurrencesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        SendAsync<List<CalendarOccurrenceDto>>(HttpMethod.Get,
            $"Calendar/GetOccurrences?from={Uri.EscapeDataString(Utc(fromUtc).ToString("o"))}&to={Uri.EscapeDataString(Utc(toUtc).ToString("o"))}", null,
            cancellationToken);

    public Task<ApiResult<CalendarEventDto>> GetCalendarEventAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<CalendarEventDto>(HttpMethod.Get, $"Calendar/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<CalendarEventDto>> CreateCalendarEventAsync(SaveCalendarEventRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<CalendarEventDto>(HttpMethod.Post, "Calendar/Create", request, cancellationToken);

    public Task<ApiResult<CalendarEventDto>> UpdateCalendarEventAsync(Guid id, SaveCalendarEventRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<CalendarEventDto>(HttpMethod.Put, $"Calendar/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> CancelCalendarOccurrenceAsync(Guid id, CancelCalendarOccurrenceRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"Calendar/CancelOccurrence/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteCalendarEventAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Calendar/Delete/{id}", null, cancellationToken);

    private static DateTime Utc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
