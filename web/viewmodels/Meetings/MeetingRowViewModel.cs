namespace web.ViewModels.Meetings;

/// <summary>Et møde i listen på siden Møder og i oversigten over mødelyd.</summary>
public class MeetingRowViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>ready, recording, paused eller stopped (klassen på mærket).</summary>
    public string StatusKind { get; set; } = string.Empty;

    public string StatusLabel { get; set; } = string.Empty;
    public string WhenText { get; set; } = string.Empty;
    public string DurationText { get; set; } = string.Empty;
    public string ParticipantsText { get; set; } = string.Empty;

    /// <summary>Lydens størrelse, eller null uden lyd.</summary>
    public string? AudioSizeText { get; set; }

    /// <summary>Optagelsen er færdig, så linket går til mødet med afspilleren og ikke til optagelsen.</summary>
    public bool IsStopped { get; set; }

    /// <summary>Referatets status til mærket på listen, fx "Referat klar" (step 16), eller null.</summary>
    public string? ReportLabel { get; set; }

    public string? ReportClass { get; set; }

    /// <summary>Projektet, mødet hører til (step 18), eller null.</summary>
    public string? ProjectName { get; set; }
}
