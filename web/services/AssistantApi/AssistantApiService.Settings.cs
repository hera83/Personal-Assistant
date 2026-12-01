using System.Net;
using System.Net.Http.Headers;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Settings;

namespace web.Services.AssistantApi;

/// <summary>Brugerens indstillinger og assistentens billede (api's SettingsController) og eksemplet på systembeskeden (AssistantController).</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<SettingsDto>> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<SettingsDto>(HttpMethod.Get, "Settings/Get", null, cancellationToken);

    public Task<ApiResult<SettingsDto>> UpdateSettingsAsync(UpdateSettingsRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<SettingsDto>(HttpMethod.Put, "Settings/Update", request, cancellationToken);

    public async Task<ApiResult<AvatarDto>> UploadAvatarAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var form = new MultipartFormDataContent();
        var file = new StreamContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.TryParse(contentType, out var type) ? type : new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        using var message = new HttpRequestMessage(HttpMethod.Post, "Settings/UploadAvatar") { Content = form };
        using var response = await SendAsync(client, message, cancellationToken);
        return await ToResultAsync<AvatarDto>(response, cancellationToken);
    }

    /// <summary>Billedet, eller NotFound, når brugeren ikke har et.</summary>
    public async Task<ApiResult<AvatarImageDto>> GetAvatarAsync(CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var message = new HttpRequestMessage(HttpMethod.Get, "Settings/GetAvatar");
        using var response = await SendAsync(client, message, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return await ToResultAsync<AvatarImageDto>(response, cancellationToken);
        }

        return new ApiResult<AvatarImageDto>
        {
            Outcome = ApiOutcome.Success,
            Value = new AvatarImageDto
            {
                Content = await response.Content.ReadAsByteArrayAsync(cancellationToken),
                ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream"
            }
        };
    }

    public async Task<ApiResult> DeleteAvatarAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, "Settings/DeleteAvatar", null, cancellationToken);

    public Task<ApiResult<PreviewPromptResponseDto>> PreviewPromptAsync(PreviewPromptRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<PreviewPromptResponseDto>(HttpMethod.Post, "Assistant/PreviewPrompt", request, cancellationToken);
}
