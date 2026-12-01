using api.Repositories.Deliverables.Dtos;

namespace api.Managers.MeetingReports.Dtos;

public class DeliverableResultDto
{
    public DeliverableOutcome Outcome { get; set; }
    public DeliverableDto? Deliverable { get; set; }

    /// <summary>Hvor filen bliver gemt, fx "Dokumenthotel/Projekter/Kundeportal/POC-specifikation – Projektmøde.md".</summary>
    public string? Path { get; set; }

    public string? Error { get; set; }

    public static DeliverableResultDto Fail(DeliverableOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
