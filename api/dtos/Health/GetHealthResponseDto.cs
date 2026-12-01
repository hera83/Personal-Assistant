namespace api.Dtos.Health;

public class GetHealthResponseDto
{
    public string Status { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
}
