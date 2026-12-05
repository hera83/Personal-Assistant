using System.Text;
using System.Text.Json;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.ReadAloud;

namespace web.Services.AssistantApi;

/// <summary>
/// Oplæsningen (step 58): brugerens egne forkortelser og den indbyggede liste (api's SpeechAbbreviationsController) og Prøv oplæsningen
/// (api's ReadAloudController: teksten, som den læses op, og som WAV).
/// </summary>
public partial class AssistantApiService
{
    public Task<ApiResult<List<SpeechAbbreviationDto>>> GetSpeechAbbreviationsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<SpeechAbbreviationDto>>(HttpMethod.Get, "SpeechAbbreviations/GetAll", null, cancellationToken);

    public Task<ApiResult<List<BuiltInSpeechAbbreviationDto>>> GetBuiltInSpeechAbbreviationsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<List<BuiltInSpeechAbbreviationDto>>(HttpMethod.Get, "SpeechAbbreviations/GetBuiltIn", null, cancellationToken);

    public Task<ApiResult<SpeechAbbreviationDto>> GetSpeechAbbreviationAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<SpeechAbbreviationDto>(HttpMethod.Get, $"SpeechAbbreviations/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<SpeechAbbreviationDto>> CreateSpeechAbbreviationAsync(SaveSpeechAbbreviationRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<SpeechAbbreviationDto>(HttpMethod.Post, "SpeechAbbreviations/Create", request, cancellationToken);

    public Task<ApiResult<SpeechAbbreviationDto>> UpdateSpeechAbbreviationAsync(Guid id, SaveSpeechAbbreviationRequestDto request,
        CancellationToken cancellationToken = default) =>
        SendAsync<SpeechAbbreviationDto>(HttpMethod.Put, $"SpeechAbbreviations/Update/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteSpeechAbbreviationAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"SpeechAbbreviations/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<ReadAloudPreviewDto>> PreviewReadAloudAsync(ReadAloudTextRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<ReadAloudPreviewDto>(HttpMethod.Post, "ReadAloud/Preview", request, cancellationToken);

    /// <summary>Teksten som WAV, streamet videre. 400, når der intet er at læse op, og 409, når rollen Tale ud ikke er sat.</summary>
    public Task<ApiResult<DownloadDto>> SpeakReadAloudAsync(ReadAloudTextRequestDto request, CancellationToken cancellationToken = default) =>
        OpenDownloadAsync(() => new HttpRequestMessage(HttpMethod.Post, "ReadAloud/Speak")
        {
            Content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json")
        }, cancellationToken);
}
