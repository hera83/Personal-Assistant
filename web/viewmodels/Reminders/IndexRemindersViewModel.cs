namespace web.ViewModels.Reminders;

public class IndexRemindersViewModel
{
    /// <summary>De kommende, den næste først.</summary>
    public List<ReminderItemViewModel> Active { get; set; } = [];

    /// <summary>De seneste, der er kommet og ikke gentages.</summary>
    public List<ReminderItemViewModel> Done { get; set; } = [];

    public string? Message { get; set; }
    public string? Error { get; set; }
}
