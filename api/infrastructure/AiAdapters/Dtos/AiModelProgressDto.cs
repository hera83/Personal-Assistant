namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Fremdriften for en download eller opdatering. Bytes er summen for alle modellens filer.</summary>
public class AiModelProgressDto
{
    public string Status { get; set; } = string.Empty;
    public long? CompletedBytes { get; set; }
    public long? TotalBytes { get; set; }
    public bool Done { get; set; }
}
