namespace api.Managers.MeetingReports.Dtos;

/// <summary>Mødets oplysninger i prompten til referatet: titel, tidspunkt, deltagere og brugerens markeringer og noter som linjer.</summary>
public class ReportPromptContextDto
{
    public string Title { get; set; } = string.Empty;

    /// <summary>Fx "26. november 2026 kl. 14.05".</summary>
    public string StartedText { get; set; } = string.Empty;

    /// <summary>Fx "1 t 12 min".</summary>
    public string DurationText { get; set; } = string.Empty;

    /// <summary>Mødets dato i dansk tid, så modellen kan regne frister ud.</summary>
    public DateOnly Date { get; set; }

    public List<string> Participants { get; set; } = [];

    /// <summary>Assistentens navn, som står foran dens svar i transskriptionen (step 17). Tom: står ikke i prompten.</summary>
    public string AssistantName { get; set; } = string.Empty;

    /// <summary>Fx "[00:12:05] Beslutning: vi vælger B".</summary>
    public List<string> Markers { get; set; } = [];

    /// <summary>Fx "[00:20:00] Husk budgettet".</summary>
    public List<string> Notes { get; set; } = [];

    /// <summary>Forslag under mødet, som brugeren bekræftede (step 17): står allerede i referatet som besluttet.</summary>
    public List<string> Confirmed { get; set; } = [];

    /// <summary>Forslag under mødet, som brugeren afviste (step 17): skal ikke med.</summary>
    public List<string> Rejected { get; set; } = [];
}
