using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.MeetingReports;

namespace web.Services.AssistantApi;

/// <summary>
/// Mødereferaterne og leverancerne (api's MeetingReportsController og DeliverablesController, step 16): referatet, rettelser, godkendelse,
/// Lav referatet igen, Transskribér igen, svaret på Spørg, opgaverne, eksporten og leverancerne.
/// </summary>
public partial class AssistantApiService
{
    public Task<ApiResult<MeetingReportDto>> GetMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingReportDto>(HttpMethod.Get, $"MeetingReports/Get/{meetingId}", null, cancellationToken);

    public async Task<ApiResult> UpdateMeetingReportSummaryAsync(Guid meetingId, UpdateReportSummaryRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Put, $"MeetingReports/UpdateSummary/{meetingId}", request, cancellationToken);

    public async Task<ApiResult> UpdateMeetingReportItemsAsync(Guid meetingId, UpdateReportItemsRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Put, $"MeetingReports/UpdateItems/{meetingId}", request, cancellationToken);

    public async Task<ApiResult> ApproveMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/Approve/{meetingId}", null, cancellationToken);

    public async Task<ApiResult> RegenerateMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/Regenerate/{meetingId}", null, cancellationToken);

    public async Task<ApiResult> RetranscribeMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/Retranscribe/{meetingId}", null, cancellationToken);

    public async Task<ApiResult> DecideMeetingReportAsync(Guid meetingId, DecideReportRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/Decide/{meetingId}", request, cancellationToken);

    public Task<ApiResult<ReportTaskDto>> AddMeetingReportTaskAsync(Guid meetingId, ReportTaskRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ReportTaskDto>(HttpMethod.Post, $"MeetingReports/AddTask/{meetingId}", request, cancellationToken);

    public async Task<ApiResult> UpdateMeetingReportTaskAsync(Guid taskId, ReportTaskRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Put, $"MeetingReports/UpdateTask/{taskId}", request, cancellationToken);

    public async Task<ApiResult> SetMeetingReportTaskDoneAsync(Guid taskId, SetReportTaskDoneRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/SetTaskDone/{taskId}", request, cancellationToken);

    public async Task<ApiResult> DeleteMeetingReportTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"MeetingReports/DeleteTask/{taskId}", null, cancellationToken);

    public Task<ApiResult<MeetingReportExportDto>> ExportMeetingReportAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingReportExportDto>(HttpMethod.Get, $"MeetingReports/Export/{meetingId}", null, cancellationToken);

    public Task<ApiResult<DownloadDto>> OpenMeetingReportDocxAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        OpenDownloadAsync($"MeetingReports/ExportDocx/{meetingId}", cancellationToken);

    public Task<ApiResult<List<MeetingSuggestionDto>>> GetMeetingSuggestionsAsync(Guid meetingId, CancellationToken cancellationToken = default) =>
        SendAsync<List<MeetingSuggestionDto>>(HttpMethod.Get, $"MeetingReports/GetSuggestions/{meetingId}", null, cancellationToken);

    public Task<ApiResult<MeetingSuggestionDto>> ConfirmMeetingSuggestionAsync(Guid id, ConfirmSuggestionRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingSuggestionDto>(HttpMethod.Post, $"MeetingReports/ConfirmSuggestion/{id}", request, cancellationToken);

    public async Task<ApiResult> RejectMeetingSuggestionAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"MeetingReports/RejectSuggestion/{id}", null, cancellationToken);

    public Task<ApiResult<List<DeliverableDto>>> GetDeliverablesAsync(Guid? meetingId, CancellationToken cancellationToken = default) =>
        SendAsync<List<DeliverableDto>>(HttpMethod.Get, meetingId is { } id ? $"Deliverables/GetAll?meetingId={id}" : "Deliverables/GetAll", null,
            cancellationToken);

    public Task<ApiResult<CreatedDeliverableDto>> CreateDeliverableAsync(CreateDeliverableRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<CreatedDeliverableDto>(HttpMethod.Post, "Deliverables/Create", request, cancellationToken);

    public async Task<ApiResult> RetryDeliverableAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"Deliverables/Retry/{id}", null, cancellationToken);
}
