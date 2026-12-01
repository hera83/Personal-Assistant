namespace web.ViewModels.Notifications;

public class NotificationItemViewModel
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;

    /// <summary>Typen på dansk, fx "Påmindelse".</summary>
    public string KindName { get; set; } = string.Empty;

    /// <summary>Ikonet fra Lucide, fx "bell".</summary>
    public string Icon { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>Tidspunktet i lokal tid, fx "14.05" i dag eller "24. nov. 14.05".</summary>
    public string TimeText { get; set; } = string.Empty;

    public bool IsRead { get; set; }
    public bool ForAdmins { get; set; }
}
