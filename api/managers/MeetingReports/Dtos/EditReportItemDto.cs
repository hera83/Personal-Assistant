using api.Data.Models;

namespace api.Managers.MeetingReports.Dtos;

/// <summary>En beslutning eller et åbent spørgsmål, som brugeren har rettet. Kildesporene følger med uændret.</summary>
public class EditReportItemDto
{
    public string Text { get; set; } = string.Empty;
    public MeetingItemOrigin Origin { get; set; }
    public List<long> SourceMs { get; set; } = [];

    /// <summary>Bekræftet under mødet (step 17): referatet beholder punktet, også når det laves igen.</summary>
    public bool Confirmed { get; set; }
}
