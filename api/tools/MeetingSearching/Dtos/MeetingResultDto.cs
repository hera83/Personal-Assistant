namespace api.Tools.MeetingSearching.Dtos;

/// <summary>Et møde fra Find møde til modellen.</summary>
public class MeetingResultDto
{
    /// <summary>Mødets id til get_meeting_transcript.</summary>
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Hvornår mødet startede, på dansk, eller null, når det ikke er startet.</summary>
    public string? Started { get; set; }

    public string Duration { get; set; } = string.Empty;

    /// <summary>Det sted i transskriptionen, der passer bedst, og tidspunktet i optagelsen (hh:mm:ss).</summary>
    public string? Excerpt { get; set; }

    public string? ExcerptAt { get; set; }
}
