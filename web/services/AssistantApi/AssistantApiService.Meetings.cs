using System.Net;
using System.Net.Http.Headers;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Meetings;

namespace web.Services.AssistantApi;

/// <summary>
/// Møderne (api's MeetingsController, step 15): listen, oprettelse med samtykke, rettelser, noter og markeringer, sletning af lyd og
/// møder, oversigten over mødelyd og lyden til afspilleren. Optagelsen går over realtidskanalen, ikke gennem servicen.
/// </summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<MeetingListItemDto>>> GetMeetingsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<MeetingListItemDto>>(HttpMethod.Get, "Meetings/GetAll", null, cancellationToken);

    public Task<ApiResult<MeetingDto>> GetMeetingAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingDto>(HttpMethod.Get, $"Meetings/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<MeetingDto>> CreateMeetingAsync(CreateMeetingRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingDto>(HttpMethod.Post, "Meetings/Create", request, cancellationToken);

    public Task<ApiResult<MeetingDto>> UpdateMeetingAsync(Guid id, UpdateMeetingRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingDto>(HttpMethod.Put, $"Meetings/Update/{id}", request, cancellationToken);

    public Task<ApiResult<MeetingNoteDto>> AddMeetingNoteAsync(Guid id, AddMeetingNoteRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingNoteDto>(HttpMethod.Post, $"Meetings/AddNote/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteMeetingNoteAsync(Guid id, Guid noteId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Meetings/DeleteNote/{id}/{noteId}", null, cancellationToken);

    public Task<ApiResult<MeetingMarkerDto>> AddMeetingMarkerAsync(Guid id, AddMeetingMarkerRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MeetingMarkerDto>(HttpMethod.Post, $"Meetings/AddMarker/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteMeetingMarkerAsync(Guid id, Guid markerId, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Meetings/DeleteMarker/{id}/{markerId}", null, cancellationToken);

    public Task<ApiResult<MeetingAudioOverviewDto>> GetMeetingAudioOverviewAsync(CancellationToken cancellationToken = default) =>
        SendAsync<MeetingAudioOverviewDto>(HttpMethod.Get, "Meetings/GetAudioOverview", null, cancellationToken);

    public async Task<ApiResult> DeleteMeetingAudioAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Meetings/DeleteAudio/{id}", null, cancellationToken);

    public async Task<ApiResult> DeleteMeetingAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Meetings/Delete/{id}", null, cancellationToken);

    public async Task<ApiResult<MeetingAudioStreamDto>> OpenMeetingAudioAsync(Guid id, RangeHeaderValue? range, CancellationToken cancellationToken = default)
    {
        var client = await CreateClientAsync(cancellationToken);
        HttpResponseMessage? response = null;
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, $"Meetings/GetAudio/{id}");
            message.Headers.Range = range;
            response = await SendAsync(client, message, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
            if (response.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.PartialContent))
            {
                // 416 (et stykke, der ligger efter filens slutning) er ikke en fejl i web: browseren får svaret, som det er.
                if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    var unsatisfiable = new ApiResult<MeetingAudioStreamDto>
                    {
                        Outcome = ApiOutcome.Success,
                        Value = new MeetingAudioStreamDto { StatusCode = 416, ContentRange = response.Content.Headers.ContentRange?.ToString() }
                    };
                    response.Dispose();
                    client.Dispose();
                    return unsatisfiable;
                }

                var failure = await ToResultAsync<MeetingAudioStreamDto>(response, cancellationToken);
                response.Dispose();
                client.Dispose();
                return failure;
            }

            return new ApiResult<MeetingAudioStreamDto>
            {
                Outcome = ApiOutcome.Success,
                Value = new MeetingAudioStreamDto
                {
                    Content = new ApiDownloadStream(await response.Content.ReadAsStreamAsync(cancellationToken), response, client),
                    ContentType = response.Content.Headers.ContentType?.MediaType ?? "audio/ogg",
                    StatusCode = (int)response.StatusCode,
                    ContentLength = response.Content.Headers.ContentLength,
                    ContentRange = response.Content.Headers.ContentRange?.ToString()
                }
            };
        }
        catch
        {
            response?.Dispose();
            client.Dispose();
            throw;
        }
    }
}
