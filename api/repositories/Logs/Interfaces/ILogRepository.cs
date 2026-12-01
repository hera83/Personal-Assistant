using api.Repositories.Logs.Dtos;

namespace api.Repositories.Logs.Interfaces;

public interface ILogRepository
{
    Task<LogSearchResultDto> SearchAsync(SearchLogsDto search, CancellationToken cancellationToken = default);
}
