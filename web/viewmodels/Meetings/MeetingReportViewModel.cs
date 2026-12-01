namespace web.ViewModels.Meetings;

/// <summary>Referatet på mødets side (step 16) efter mockup'en: resumé og hovedpunkter, beslutninger, opgaver og åbne spørgsmål.</summary>
public class MeetingReportViewModel
{
    /// <summary>waiting (Spørg), pending (i kø eller laves), ready, failed eller empty.</summary>
    public string Phase { get; set; } = string.Empty;

    public string StatusLabel { get; set; } = string.Empty;

    /// <summary>Mærkets klasse, fx badge-info.</summary>
    public string StatusClass { get; set; } = string.Empty;

    public bool CanEdit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanRegenerate { get; set; }
    public bool CanExport { get; set; }

    /// <summary>"AI-genereret af Mette", når en model lavede referatet.</summary>
    public string? GeneratedBy { get; set; }

    public List<string> SummaryParagraphs { get; set; } = [];
    public List<string> KeyPoints { get; set; } = [];
    public List<ReportItemViewModel> Decisions { get; set; } = [];
    public List<ReportTaskViewModel> Tasks { get; set; } = [];
    public List<ReportItemViewModel> OpenQuestions { get; set; } = [];
    public string? Error { get; set; }
    public Guid? ReportFileId { get; set; }
    public bool CanRetranscribe { get; set; }

    /// <summary>Teksten om Transskribér igen, fx "Transskriberes igen …", eller null.</summary>
    public string? RetranscriptionText { get; set; }

    public bool RetranscriptionFailed { get; set; }

    /// <summary>Referatet eller transskriptionen laves, så siden henter status igen (js/meeting-details.js).</summary>
    public bool Working { get; set; }
}
