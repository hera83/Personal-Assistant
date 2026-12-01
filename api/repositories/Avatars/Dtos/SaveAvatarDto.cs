namespace api.Repositories.Avatars.Dtos;

/// <summary>Et billede, der allerede er tjekket (type og størrelse, files.md regel 8). Indholdet læses som stream.</summary>
public class SaveAvatarDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Endelsen med punktum og små bogstaver, fx ".png".</summary>
    public string Extension { get; set; } = string.Empty;
}
