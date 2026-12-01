namespace api.Dtos.Health;

public static class HealthMapper
{
    public static GetHealthResponseDto ToGetHealthResponseDto(string status, DateTime timestampUtc) =>
        new() { Status = status, TimestampUtc = timestampUtc };
}
