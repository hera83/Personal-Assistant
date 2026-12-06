using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Conversations;

namespace web.Services.AssistantApi;

/// <summary>Samtaler (api's ConversationsController): historikken, søgning, visning og sletning. Beskeder sendes og streames på realtidskanalen.</summary>
public partial class AssistantApiService
{
    public Task<ApiResult<ConversationDto>> GetConversationAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<ConversationDto>(HttpMethod.Get, $"Conversations/GetById/{id}", null, cancellationToken);

    public Task<ApiResult<ConversationHistoryDto>> GetConversationsAsync(int skip, int take, bool includeProjects = false,
        CancellationToken cancellationToken = default) =>
        SendAsync<ConversationHistoryDto>(HttpMethod.Get,
            $"Conversations/GetAll?skip={skip}&take={take}{(includeProjects ? "&includeProjects=true" : string.Empty)}", null, cancellationToken);

    public Task<ApiResult<ConversationSearchDto>> SearchConversationsAsync(string query, int take, CancellationToken cancellationToken = default) =>
        SendAsync<ConversationSearchDto>(HttpMethod.Get, $"Conversations/Search?query={Uri.EscapeDataString(query)}&take={take}", null, cancellationToken);

    public async Task<ApiResult> DeleteConversationAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync<object>(HttpMethod.Delete, $"Conversations/Delete/{id}", null, cancellationToken);

    public Task<ApiResult<DeleteAllConversationsResponseDto>> DeleteAllConversationsAsync(bool outsideProjects = false,
        CancellationToken cancellationToken = default) =>
        SendAsync<DeleteAllConversationsResponseDto>(HttpMethod.Delete,
            outsideProjects ? "Conversations/DeleteAll?outsideProjects=true" : "Conversations/DeleteAll", null, cancellationToken);
}
