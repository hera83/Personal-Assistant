using web.Services.AssistantApi.Interfaces;

namespace web.Services.AssistantApi;

public class AssistantApiConfigurationProvider(IConfiguration configuration) : IAssistantApiConfigurationProvider
{
    public Task<AssistantApiSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var settings = new AssistantApiSettings
        {
            BaseUrl = configuration["AssistantApi:BaseUrl"] ?? string.Empty,
            ApiKey = configuration["AssistantApi:ApiKey"],
            RequestTimeoutSeconds = int.TryParse(configuration["AssistantApi:RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : 30
        };

        return Task.FromResult(settings);
    }
}
