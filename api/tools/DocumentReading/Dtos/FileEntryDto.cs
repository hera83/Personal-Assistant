namespace api.Tools.DocumentReading.Dtos;

public class FileEntryDto
{
    public string Name { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Hvornår indholdet sidst blev ændret (UTC).</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>user, assistant, upload, mail eller web.</summary>
    public string Source { get; set; } = string.Empty;
}
