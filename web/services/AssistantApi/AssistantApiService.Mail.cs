using System.Net;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Mail;
using web.Services.AssistantApi.Dtos.Mailbox;
using web.Services.AssistantApi.Dtos.SystemMail;

namespace web.Services.AssistantApi;

/// <summary>
/// Assistentens postkasse (step 20): opsætningen (api's MailboxController, kun administratorer), mails for postkassens ejer og Del (MailController)
/// og systemets mails til Glemt adgangskode? (SystemMailController, uden bruger-kontekst).
/// </summary>
public partial class AssistantApiService
{
    /// <summary>Test forbindelse logger ind med IMAP og SMTP hver for sig, og postkassens timeout kan være op til 300 s.</summary>
    private static readonly TimeSpan MailboxTestTimeout = TimeSpan.FromSeconds(320);

    /// <summary>Kald, der taler med postkassens server (sletning, vedhæftninger og afsendelse).</summary>
    private static readonly TimeSpan MailServerTimeout = TimeSpan.FromSeconds(180);

    public Task<ApiResult<GetMailboxDto>> GetMailboxAsync(CancellationToken cancellationToken = default) =>
        SendAsync<GetMailboxDto>(HttpMethod.Get, "Mailbox/Get", null, cancellationToken);

    public Task<ApiResult<MailboxDto>> SaveMailboxAsync(SaveMailboxRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<MailboxDto>(HttpMethod.Put, "Mailbox/Save", request, cancellationToken);

    public async Task<ApiResult> DeleteMailboxAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, "Mailbox/Delete", null, cancellationToken);

    public Task<ApiResult<TestMailboxResponseDto>> TestMailboxAsync(CancellationToken cancellationToken = default) =>
        SendAsync<TestMailboxResponseDto>(HttpMethod.Post, "Mailbox/Test", null, cancellationToken, MailboxTestTimeout);

    public Task<ApiResult<MailStatusDto>> GetMailStatusAsync(CancellationToken cancellationToken = default) =>
        SendAsync<MailStatusDto>(HttpMethod.Get, "Mail/GetStatus", null, cancellationToken);

    public Task<ApiResult<MailListDto>> GetMailsAsync(int skip, int take, string? query, CancellationToken cancellationToken = default) =>
        SendAsync<MailListDto>(HttpMethod.Get,
            $"Mail/GetAll?skip={skip}&take={take}" + (string.IsNullOrWhiteSpace(query) ? string.Empty : "&query=" + Uri.EscapeDataString(query.Trim())),
            null, cancellationToken);

    public Task<ApiResult<MailDto>> GetMailAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<MailDto>(HttpMethod.Get, $"Mail/GetById/{id}", null, cancellationToken);

    public async Task<ApiResult> MarkMailReadAsync(Guid id, bool isRead, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, $"Mail/MarkRead/{id}", new MarkMailReadRequestDto { IsRead = isRead }, cancellationToken);

    public async Task<ApiResult> DeleteMailAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Mail/Delete/{id}", null, cancellationToken, MailServerTimeout);

    public Task<ApiResult<SavedMailAttachmentDto>> SaveMailAttachmentAsync(Guid id, SaveMailAttachmentRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<SavedMailAttachmentDto>(HttpMethod.Post, $"Mail/SaveAttachment/{id}", request, cancellationToken, MailServerTimeout);

    public Task<ApiResult<SentMailDto>> SendMailAsync(SendMailRequestDto request, CancellationToken cancellationToken = default) =>
        SendAsync<SentMailDto>(HttpMethod.Post, "Mail/Send", request, cancellationToken, MailServerTimeout);

    /// <summary>Vedhæftningen som en stream, der skal lukkes efter brug (den lukker også forbindelsen til api), eller udfaldet fra api.</summary>
    public async Task<ApiResult<MailAttachmentDownloadDto>> OpenMailAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var client = await CreateClientAsync(cancellationToken);
        client.Timeout = MailServerTimeout;
        HttpResponseMessage? response = null;
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Get, $"Mail/DownloadAttachment/{id}?attachmentId={attachmentId}");
            response = await SendAsync(client, message, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                var failure = await ToResultAsync<MailAttachmentDownloadDto>(response, cancellationToken);
                response.Dispose();
                client.Dispose();
                return failure;
            }

            var disposition = response.Content.Headers.ContentDisposition;
            return new ApiResult<MailAttachmentDownloadDto>
            {
                Outcome = ApiOutcome.Success,
                Value = new MailAttachmentDownloadDto
                {
                    Content = new ApiDownloadStream(await response.Content.ReadAsStreamAsync(cancellationToken), response, client),
                    FileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"') ?? "vedhæftning"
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

    /// <summary>Én leverance (til Del, step 20).</summary>
    public Task<ApiResult<Dtos.Deliverables.DeliverableDto>> GetDeliverableAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<Dtos.Deliverables.DeliverableDto>(HttpMethod.Get, $"Deliverables/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<SystemMailStatusDto>> GetSystemMailStatusAsync(CancellationToken cancellationToken = default) =>
        SendAsync<SystemMailStatusDto>(HttpMethod.Get, "SystemMail/GetStatus", null, cancellationToken);

    public async Task<ApiResult> SendSystemMailAsync(SendSystemMailRequestDto request, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Post, "SystemMail/Send", request, cancellationToken, MailServerTimeout);
}
