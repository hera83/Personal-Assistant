namespace api.Managers.Settings.Dtos;

/// <summary>Et uploadet billede. Content skal kunne spoles tilbage (CanSeek), fordi starten læses, før filen gemmes.</summary>
public class UploadAvatarDto
{
    public Stream Content { get; set; } = Stream.Null;
    public string FileName { get; set; } = string.Empty;
    public long Length { get; set; }
}
