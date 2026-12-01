namespace api.Dtos.Settings;

/// <summary>Assistentens billede. Selve billedet hentes med GET Settings/GetAvatar.</summary>
public class AvatarItemDto
{
    /// <summary>Ændres ved hver upload, så adressen til billedet kan caches.</summary>
    public string Version { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UpdatedAt { get; set; }
}
