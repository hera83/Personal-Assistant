using web.Managers.Mailbox.Dtos;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Mailbox;

namespace web.Managers.Mailbox.Interfaces;

/// <summary>Fanen Indstillinger → Postkasse (step 20): postkassen i api og brugerne i web, som kan være dens ejer.</summary>
public interface IMailboxManager
{
    Task<MailboxSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<ApiResult<MailboxDto>> SaveAsync(SaveMailboxRequestDto request, CancellationToken cancellationToken = default);

    Task<ApiResult<TestMailboxResponseDto>> TestAsync(CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteAsync(CancellationToken cancellationToken = default);
}
