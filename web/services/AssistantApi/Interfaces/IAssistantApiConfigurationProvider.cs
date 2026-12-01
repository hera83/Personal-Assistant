namespace web.Services.AssistantApi.Interfaces;

public interface IAssistantApiConfigurationProvider
{
    Task<AssistantApiSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default);
}
