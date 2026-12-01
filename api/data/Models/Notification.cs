namespace api.Data.Models;

/// <summary>
/// En notifikation i appen (step 19): titel, kort tekst og siden, den åbner. Jobbet sender den på realtidskanalen og som push og sætter
/// DeliveredAt. En notifikation til alle administratorer (Audience = Admins, UserId = null) deler jobbet ud til hver administrator.
/// Bruger-ejet.
/// </summary>
public class Notification : EntityBase
{
    /// <summary>Modtageren, eller null for en notifikation til alle administratorer.</summary>
    public Guid? UserId { get; set; }

    public NotificationAudience Audience { get; set; } = NotificationAudience.User;
    public NotificationKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }

    /// <summary>Siden i web, notifikationen åbner, fx "/Meetings/Details/{id}#referat".</summary>
    public string? Url { get; set; }

    /// <summary>Den samme hændelse giver kun én notifikation pr. modtager, fx "report-ready:{id}:{tidspunkt}".</summary>
    public string? DedupeKey { get; set; }

    public DateTime? ReadAt { get; set; }

    /// <summary>Jobbet har sendt den på realtidskanalen og som push (eller sprunget push over). null = venter.</summary>
    public DateTime? DeliveredAt { get; set; }
}
