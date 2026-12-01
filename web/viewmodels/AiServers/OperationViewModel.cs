namespace web.ViewModels.AiServers;

/// <summary>En modeloperation til listen og til live-opdateringen (JSON).</summary>
public class OperationViewModel
{
    public Guid Id { get; set; }
    public string KindLabel { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = string.Empty;

    /// <summary>Serverens status oversat, fx "Henter filer".</summary>
    public string? StatusText { get; set; }

    /// <summary>0-100, når serveren oplyser størrelsen.</summary>
    public int? Percent { get; set; }

    public string? ProgressText { get; set; }
    public bool IsActive { get; set; }
    public bool CanCancel { get; set; }
    public string? Error { get; set; }
    public string TimeText { get; set; } = string.Empty;
}
