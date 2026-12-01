using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.UserData;

namespace web.Services.AssistantApi;

public partial class AssistantApiService
{
    public async Task<ApiResult<DeleteUserDataResponseDto>> DeleteUserDataAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Delete, $"UserData/Delete/{userId}"), cancellationToken);
        return await ToResultAsync<DeleteUserDataResponseDto>(response, cancellationToken);
    }
}
