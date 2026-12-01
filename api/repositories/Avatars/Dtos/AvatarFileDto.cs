namespace api.Repositories.Avatars.Dtos;

/// <summary>Filen til visning: den absolutte sti og typen.</summary>
public class AvatarFileDto
{
    public string AbsolutePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
