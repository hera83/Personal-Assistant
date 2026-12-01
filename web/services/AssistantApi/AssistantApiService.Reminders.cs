using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Reminders;

namespace web.Services.AssistantApi;

/// <summary>Påmindelserne (api's RemindersController, step 19): listen, én påmindelse, oprettelse, rettelse, udsæt og sletning.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<ReminderDto>>> GetRemindersAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<ReminderDto>>(HttpMethod.Get, "Reminders/GetAll", null, cancellationToken);

    public Task<ApiResult<ReminderDto>> GetReminderAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<ReminderDto>(HttpMethod.Get, $"Reminders/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<ReminderDto>> CreateReminderAsync(SaveReminderRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ReminderDto>(HttpMethod.Post, "Reminders/Create", request, cancellationToken);

    public Task<ApiResult<ReminderDto>> UpdateReminderAsync(Guid id, SaveReminderRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ReminderDto>(HttpMethod.Put, $"Reminders/Update/{id}", request, cancellationToken);

    public Task<ApiResult<ReminderDto>> SnoozeReminderAsync(Guid id, SnoozeReminderRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ReminderDto>(HttpMethod.Post, $"Reminders/Snooze/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteReminderAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Reminders/Delete/{id}", null, cancellationToken);
}
