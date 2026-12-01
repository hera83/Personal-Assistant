using api.Repositories.Logs.Dtos;

namespace api.Dtos.Logs;

public static class LogsMapper
{
    public static SearchLogsDto ToSearchLogsDto(this SearchLogsRequestDto request) => new()
    {
        Level = request.Level,
        Text = request.Text,
        FromUtc = request.FromUtc,
        ToUtc = request.ToUtc,
        Page = request.Page,
        PageSize = request.PageSize
    };

    public static SearchLogsResponseDto ToSearchLogsResponseDto(this LogSearchResultDto result) => new()
    {
        Items = result.Items.Select(x => new LogItemDto
        {
            Id = x.Id,
            TimestampUtc = x.TimestampUtc,
            Level = x.Level,
            Message = x.Message,
            Exception = x.Exception,
            Properties = x.Properties
        }).ToList(),
        TotalCount = result.TotalCount,
        Page = result.Page,
        PageSize = result.PageSize
    };
}
