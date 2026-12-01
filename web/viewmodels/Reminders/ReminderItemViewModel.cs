namespace web.ViewModels.Reminders;

public class ReminderItemViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Hvornår, fx "i morgen kl. 09.00", eller hvornår den kom ("kom i går kl. 14.30").</summary>
    public string WhenText { get; set; } = string.Empty;

    /// <summary>Fx "Hver dag", eller null for en, der ikke gentages.</summary>
    public string? RecurrenceText { get; set; }

    public bool FromAssistant { get; set; }
    public bool IsDone { get; set; }
}
