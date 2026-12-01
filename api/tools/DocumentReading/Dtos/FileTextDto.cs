namespace api.Tools.DocumentReading.Dtos;

/// <summary>Et stykke af en tekstfil. NextOffset er sat, når der er mere at læse.</summary>
public class FileTextDto
{
    public string Path { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int TotalChars { get; set; }
    public int? NextOffset { get; set; }
}
