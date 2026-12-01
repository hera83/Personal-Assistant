namespace api.Repositories.Avatars.Dtos;

/// <summary>Assistentens billede for en bruger. UpdatedAt ændres ved hver ny upload og bruges som version i adressen til billedet.</summary>
public class AvatarDto
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UpdatedAt { get; set; }
}
