namespace web.Services.AssistantApi.Dtos.Settings;

/// <summary>Assistentens billede. Version ændres ved hver upload.</summary>
public class AvatarDto
{
    public string Version { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UpdatedAt { get; set; }
}
