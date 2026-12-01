using api.Data.Models;
using api.Repositories.MeetingReports.Dtos;
using api.Repositories.TaskItems.Dtos;

namespace api.Managers.MeetingReports.Dtos;

/// <summary>Referatet til siden og værktøjet Hent referat med opgaverne og Transskribér igen.</summary>
public class MeetingReportViewDto
{
    public Guid MeetingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public long DurationMs { get; set; }

    /// <summary>null, mens mødet optager (eller endnu ikke er startet).</summary>
    public MeetingReportDto? Report { get; set; }

    public List<TaskItemDto> Tasks { get; set; } = [];
    public RetranscriptionStatus Retranscription { get; set; }
    public DateTime? RetranscribedAt { get; set; }
    public string? RetranscriptionError { get; set; }

    /// <summary>Mødet har lyd, og rollen Transskription har en aktiv model.</summary>
    public bool CanRetranscribe { get; set; }
}
