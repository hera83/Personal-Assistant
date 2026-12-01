namespace api.Tools.TranscriptReading.Dtos;

/// <summary>Et stykke af et mødes transskription til modellen. NextOffset er sat, når der er mere at læse.</summary>
public class TranscriptTextDto
{
    public Guid MeetingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Started { get; set; }
    public string Duration { get; set; } = string.Empty;

    /// <summary>Optagelsen kører stadig, så der kommer mere.</summary>
    public bool Live { get; set; }

    public List<string> Participants { get; set; } = [];

    /// <summary>Linjer som "[00:12:05] tekst". Assistentens svar har dens navn foran.</summary>
    public string Text { get; set; } = string.Empty;

    public int Offset { get; set; }
    public int TotalChars { get; set; }
    public int? NextOffset { get; set; }
}
