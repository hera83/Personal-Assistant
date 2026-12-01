namespace api.Data.Models;

/// <summary>Assistentens billede for en bruger (files.md): filen ligger i app_files/Avatars/, og rækken er dens metadata. Én pr. bruger.</summary>
public class Avatar : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Navnet, som brugeren uploadede filen med.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Stien i forhold til app_files/, fx Avatars/3f2a….png.</summary>
    public string RelativePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
