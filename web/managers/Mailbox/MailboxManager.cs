using web.Managers.Mailbox.Dtos;
using web.Managers.Mailbox.Interfaces;
using web.Repositories.Users.Interfaces;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Mailbox;
using web.Services.AssistantApi.Interfaces;

namespace web.Managers.Mailbox;

/// <summary>
/// Fanen Postkasse (step 20) kombinerer postkassen i api med brugerne i web, der kan vælges som ejer (hybrid-reglen i managers.md). Gem, test og
/// sletning går direkte til api, som også fører adgangsloggen.
/// </summary>
public class MailboxManager(IAssistantApiService assistantApi, IUserRepository userRepository) : IMailboxManager
{
    public async Task<MailboxSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var mailbox = await assistantApi.GetMailboxAsync(cancellationToken);
        if (!mailbox.IsSuccess)
        {
            throw new InvalidOperationException($"Uventet svar fra api: {mailbox.Outcome}. {mailbox.Message}");
        }

        return new MailboxSettingsDto
        {
            Mailbox = mailbox.Value?.Mailbox,
            Users = (await userRepository.GetAllAsync(cancellationToken)).Where(x => x.IsActive).ToList()
        };
    }

    public Task<ApiResult<MailboxDto>> SaveAsync(SaveMailboxRequestDto request, CancellationToken cancellationToken = default) =>
        assistantApi.SaveMailboxAsync(request, cancellationToken);

    public Task<ApiResult<TestMailboxResponseDto>> TestAsync(CancellationToken cancellationToken = default) => assistantApi.TestMailboxAsync(cancellationToken);

    public Task<ApiResult> DeleteAsync(CancellationToken cancellationToken = default) => assistantApi.DeleteMailboxAsync(cancellationToken);
}
