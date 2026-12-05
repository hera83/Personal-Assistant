using System.Net;
using System.Net.Http.Headers;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Documents;

namespace web.Services.AssistantApi;

/// <summary>Brugerens dokumenter (api's DocumentsController): mapper, filer, upload, vedhæftninger, papirkurv, versioner og søgning.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<DocumentTreeDto>> GetDocumentTreeAsync(CancellationToken cancellationToken = default) =>
        SendAsync<DocumentTreeDto>(HttpMethod.Get, "Documents/GetTree", null, cancellationToken);

    public Task<ApiResult<DocumentFolderDto>> GetDocumentFolderAsync(Guid? id, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFolderDto>(HttpMethod.Get, id is null ? "Documents/GetFolder" : $"Documents/GetFolder/{id}", null, cancellationToken);

    public Task<ApiResult<DocumentFolderResultDto>> CreateDocumentFolderAsync(CreateDocumentFolderRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFolderResultDto>(HttpMethod.Post, "Documents/CreateFolder", request, cancellationToken);

    public Task<ApiResult<DocumentFolderResultDto>> UpdateDocumentFolderAsync(Guid id, UpdateDocumentFolderRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFolderResultDto>(HttpMethod.Put, $"Documents/UpdateFolder/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Documents/DeleteFolder/{id}", null, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> CreateDocumentFileAsync(CreateDocumentFileRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileResultDto>(HttpMethod.Post, "Documents/CreateFile", request, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> UploadDocumentAsync(Guid folderId, Stream content, string fileName, string contentType,
        CancellationToken cancellationToken = default) =>
        PostFileAsync("Documents/UploadFile", folderId, content, fileName, contentType, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> AttachDocumentAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default) =>
        PostFileAsync("Documents/Attach", null, content, fileName, contentType, cancellationToken);

    /// <summary>Det, der kan uploades og laves til Markdown (step 54), til accept på upload og vedhæftninger.</summary>
    public Task<ApiResult<DocumentUploadTypesDto>> GetDocumentUploadTypesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<DocumentUploadTypesDto>(HttpMethod.Get, "Documents/GetUploadTypes", null, cancellationToken);

    public Task<ApiResult<DocumentFileDto>> GetDocumentFileAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileDto>(HttpMethod.Get, $"Documents/GetFile/{id}", null, cancellationToken);

    /// <summary>Filen som en stream, der skal lukkes efter brug (den lukker også forbindelsen til api), eller NotFound.</summary>
    public Task<ApiResult<DownloadDto>> OpenDocumentDownloadAsync(Guid id, CancellationToken cancellationToken = default) =>
        OpenDownloadAsync($"Documents/DownloadFile/{id}", cancellationToken);

    /// <summary>Et Markdown-dokument som Word (step 25), som OpenDocumentDownloadAsync. BadRequest for andre filer end .md.</summary>
    public Task<ApiResult<DownloadDto>> OpenDocumentDocxAsync(Guid id, CancellationToken cancellationToken = default) =>
        OpenDownloadAsync($"Documents/ExportDocx/{id}", cancellationToken);

    /// <summary>Et Markdown-dokument som Word, Excel eller PDF (step 55), som OpenDocumentDownloadAsync. BadRequest for et ukendt format og andre filer end .md.</summary>
    public Task<ApiResult<DownloadDto>> OpenDocumentExportAsync(Guid id, string format, CancellationToken cancellationToken = default) =>
        OpenDownloadAsync($"Documents/Export/{id}?format={Uri.EscapeDataString(format)}", cancellationToken);

    /// <summary>En fil fra api som en stream, der først læses, når den sendes videre (ResponseHeadersRead).</summary>
    private Task<ApiResult<DownloadDto>> OpenDownloadAsync(string path, CancellationToken cancellationToken) =>
        OpenDownloadAsync(() => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);

    /// <summary>Som ovenfor med en anden forespørgsel, fx en POST med en body (Prøv oplæsningen, step 58).</summary>
    private async Task<ApiResult<DownloadDto>> OpenDownloadAsync(Func<HttpRequestMessage> createMessage, CancellationToken cancellationToken)
    {
        var client = await CreateClientAsync(cancellationToken);
        HttpResponseMessage? response = null;
        try
        {
            using var message = createMessage();
            response = await SendAsync(client, message, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                var failure = await ToResultAsync<DownloadDto>(response, cancellationToken);
                response.Dispose();
                client.Dispose();
                return failure;
            }

            var disposition = response.Content.Headers.ContentDisposition;
            return new ApiResult<DownloadDto>
            {
                Outcome = ApiOutcome.Success,
                Value = new DownloadDto
                {
                    Content = new ApiDownloadStream(await response.Content.ReadAsStreamAsync(cancellationToken), response, client),
                    ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream",
                    FileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"') ?? "fil"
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

    public Task<ApiResult<DocumentFileResultDto>> UpdateDocumentContentAsync(Guid id, UpdateDocumentContentRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileResultDto>(HttpMethod.Put, $"Documents/UpdateFileContent/{id}", request, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> UpdateDocumentFileAsync(Guid id, UpdateDocumentFileRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileResultDto>(HttpMethod.Put, $"Documents/UpdateFile/{id}", request, cancellationToken);

    public async Task<ApiResult> DeleteDocumentFileAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Documents/DeleteFile/{id}", null, cancellationToken);

    public Task<ApiResult<DocumentTrashDto>> GetDocumentTrashAsync(CancellationToken cancellationToken = default) =>
        SendAsync<DocumentTrashDto>(HttpMethod.Get, "Documents/GetTrash", null, cancellationToken);

    public Task<ApiResult<DocumentFolderResultDto>> RestoreDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFolderResultDto>(HttpMethod.Post, $"Documents/RestoreFolder/{id}", null, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> RestoreDocumentFileAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileResultDto>(HttpMethod.Post, $"Documents/RestoreFile/{id}", null, cancellationToken);

    public async Task<ApiResult> PurgeDocumentFolderAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Documents/PurgeFolder/{id}", null, cancellationToken);

    public async Task<ApiResult> PurgeDocumentFileAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Documents/PurgeFile/{id}", null, cancellationToken);

    public Task<ApiResult<EmptyTrashResultDto>> EmptyDocumentTrashAsync(CancellationToken cancellationToken = default) =>
        SendAsync<EmptyTrashResultDto>(HttpMethod.Delete, "Documents/EmptyTrash", null, cancellationToken);

    public Task<ApiResult<DocumentVersionsDto>> GetDocumentVersionsAsync(Guid fileId, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentVersionsDto>(HttpMethod.Get, $"Documents/GetVersions/{fileId}", null, cancellationToken);

    public Task<ApiResult<DocumentVersionDto>> GetDocumentVersionAsync(Guid versionId, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentVersionDto>(HttpMethod.Get, $"Documents/GetVersion/{versionId}", null, cancellationToken);

    public Task<ApiResult<DocumentFileResultDto>> RestoreDocumentVersionAsync(Guid versionId, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentFileResultDto>(HttpMethod.Post, $"Documents/RestoreVersion/{versionId}", null, cancellationToken);

    public Task<ApiResult<DocumentSearchDto>> SearchDocumentsAsync(string query, int take, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentSearchDto>(HttpMethod.Get, $"Documents/Search?query={Uri.EscapeDataString(query)}&take={take}", null, cancellationToken);

    public Task<ApiResult<DocumentChunkDto>> GetDocumentChunkAsync(Guid fileId, int ordinal, CancellationToken cancellationToken = default) =>
        SendAsync<DocumentChunkDto>(HttpMethod.Get, $"Documents/GetChunk/{fileId}?ordinal={ordinal}", null, cancellationToken);

    /// <summary>Sender en fil som multipart (feltet file, og for UploadFile også folderId).</summary>
    private async Task<ApiResult<DocumentFileResultDto>> PostFileAsync(string endpoint, Guid? folderId, Stream content, string fileName, string contentType,
        CancellationToken cancellationToken)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var form = new MultipartFormDataContent();
        if (folderId is { } id)
        {
            form.Add(new StringContent(id.ToString()), "folderId");
        }

        var file = new StreamContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.TryParse(contentType, out var type) ? type : new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = form };
        using var response = await SendAsync(client, message, cancellationToken);
        return await ToResultAsync<DocumentFileResultDto>(response, cancellationToken);
    }
}
