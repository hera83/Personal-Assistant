using api.Repositories.Notifications.Dtos;

namespace api.Managers.Notifications.Dtos;

/// <summary>Et gennemløb af jobbet: hvad der blev lavet og leveret, og antallet af ulæste pr. bruger til realtidskanalen.</summary>
public class NotificationRunDto
{
    public int RemindersFired { get; set; }
    public int TasksDue { get; set; }

    /// <summary>Påmindelser før aftaler i kalenderen (step 21).</summary>
    public int EventReminders { get; set; }

    /// <summary>Notifikationer til alle administratorer, der er delt ud til hver administrator.</summary>
    public int FannedOut { get; set; }

    public int Pushed { get; set; }

    /// <summary>Notifikationerne, der blev leveret, ældste først. Jobbet sender dem på realtidskanalen.</summary>
    public List<NotificationDto> Delivered { get; set; } = [];

    public Dictionary<Guid, int> UnreadCounts { get; set; } = [];
}
