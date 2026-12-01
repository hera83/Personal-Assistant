using System.Globalization;
using api.Data.Models;
using api.Extensions;
using api.Repositories.CalendarEvents.Dtos;
using api.Repositories.Notifications.Dtos;
using api.Repositories.Reminders.Dtos;
using api.Repositories.TaskItems.Dtos;
using api.Services.WebPush.Dtos.Push;

namespace api.Managers.Notifications;

/// <summary>
/// Teksterne, siderne og nøglerne mod dubletter for notifikationerne (ren hjælper, step 19), så de står ét sted. Managers, der laver
/// notifikationer (referater, hukommelse, modeloperationer og forbindelser), bruger dem. Siderne er web's sider. Push har kun titlen og en
/// kort tekst og åbner notifikationen gennem /Notifications/Open/{id}, som markerer den som læst.
/// </summary>
public static class NotificationTexts
{
    public const int MaxTitleChars = 200;
    public const int MaxBodyChars = 120;

    /// <summary>Teksten på én linje og højst max tegn (med … til sidst, når den er kortet af).</summary>
    public static string Short(string text, int max = MaxBodyChars)
    {
        var value = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return value.Length <= max ? value : value[..(max - 1)].TrimEnd() + "…";
    }

    public static CreateNotificationDto Reminder(ReminderDto reminder) => new()
    {
        UserId = reminder.UserId,
        Kind = NotificationKind.Reminder,
        Title = "Påmindelse",
        Body = Short(reminder.Text),
        Url = "/Reminders",
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"reminder:{reminder.Id:N}:{reminder.DueAt.Ticks}")
    };

    /// <summary>
    /// Påmindelsen før en aftale (step 21). Siden er dagen i kalenderen. Nøglen har forekomstens start, så hver forekomst giver én påmindelse,
    /// og en aftale, der er flyttet, giver en ny.
    /// </summary>
    public static CreateNotificationDto CalendarEvent(CalendarOccurrenceDto occurrence, DateTime now, TimeZoneInfo zone)
    {
        // "kl. 10.00" i dag, "i morgen kl. 10.00" og ellers "torsdag 3. december kl. 10.00", fordi påmindelsen kan komme op til en uge før.
        var danish = CultureInfo.GetCultureInfo("da-DK");
        var today = DateOnly.FromDateTime(TimeZoneHelper.ToLocal(now, zone));
        var day = occurrence.Date == today ? string.Empty
            : occurrence.Date == today.AddDays(1) ? "i morgen "
            : occurrence.Date.ToString("dddd d. MMMM ", danish);
        var when = occurrence.IsAllDay
            ? (day.Length == 0 ? "i dag" : day.TrimEnd())
            : day + TimeZoneHelper.ToLocal(occurrence.StartsAt, zone).ToString("'kl.' HH.mm", danish);
        return new CreateNotificationDto
        {
            UserId = occurrence.UserId,
            Kind = NotificationKind.CalendarEvent,
            Title = Short($"{occurrence.Title} {when}", MaxTitleChars),
            Body = Short(occurrence.Location is { Length: > 0 } location ? $"Sted: {location}" : "Aftale i din kalender."),
            Url = "/Calendar?visning=dag&dato=" + occurrence.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DedupeKey = string.Create(CultureInfo.InvariantCulture, $"calendar:{occurrence.EventId:N}:{occurrence.StartsAt.Ticks}")
        };
    }

    public static CreateNotificationDto ReportReady(Guid userId, Guid meetingId, string meetingTitle, DateTime generatedAt) => new()
    {
        UserId = userId,
        Kind = NotificationKind.ReportReady,
        Title = Short($"Referatet af »{meetingTitle}« er klar", MaxTitleChars),
        Body = "Gennemse resuméet, beslutningerne og opgaverne.",
        Url = $"/Meetings/Details/{meetingId}#referat",
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"report-ready:{meetingId:N}:{generatedAt.Ticks}")
    };

    /// <summary>Højst én om dagen pr. bruger (dansk dato), så mange samtaler ikke giver mange notifikationer.</summary>
    public static CreateNotificationDto MemorySuggestions(Guid userId, DateOnly localDate) => new()
    {
        UserId = userId,
        Kind = NotificationKind.MemorySuggestions,
        Title = "Nye forslag til hukommelsen",
        Body = "Assistenten har forslag til, hvad den skal huske. Godkend eller afvis dem under Hukommelse.",
        Url = "/Memory",
        DedupeKey = "memory-suggestions:" + localDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    };

    public static CreateNotificationDto TaskDue(DueTaskItemDto task) => new()
    {
        UserId = task.UserId,
        Kind = NotificationKind.TaskDue,
        Title = "Frist i morgen",
        Body = Short(task.Title),
        Url = task.ProjectId is { } projectId ? $"/Projects/Details/{projectId}?fane=opgaver"
            : task.MeetingId is { } meetingId ? $"/Meetings/Details/{meetingId}#opgaver"
            : "/Overview",
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"task-due:{task.Id:N}:{task.DueDate:yyyy-MM-dd}")
    };

    /// <summary>En hentning eller opdatering af en model er færdig eller fejlet: til administratoren, der startede den, ellers til alle administratorer.</summary>
    public static CreateNotificationDto ModelOperation(Guid operationId, Guid serverId, string serverName, string modelName, ModelOperationKind kind,
        bool completed, string? error, Guid? requestedByUserId) => new()
    {
        UserId = requestedByUserId,
        Audience = requestedByUserId is null ? NotificationAudience.Admins : NotificationAudience.User,
        Kind = NotificationKind.ModelOperation,
        Title = Short((completed, kind) switch
        {
            (true, ModelOperationKind.Update) => $"Modellen {modelName} er opdateret",
            (true, _) => $"Modellen {modelName} er hentet",
            (false, ModelOperationKind.Update) => $"Opdateringen af {modelName} fejlede",
            _ => $"Hentningen af {modelName} fejlede"
        }, MaxTitleChars),
        Body = Short(completed ? $"På {serverName}." : $"På {serverName}: {error ?? "ukendt fejl"}"),
        Url = $"/AiServers/Models/{serverId}",
        DedupeKey = $"model-operation:{operationId:N}"
    };

    /// <summary>Statusjobbet fik en fejl fra en forbindelse, der svarede sidst: til alle administratorer. Fejlen står på siden og ikke i push.</summary>
    public static CreateNotificationDto ConnectionDown(Guid connectionId, string name, string page, string url, DateTime checkedAt) => new()
    {
        Audience = NotificationAudience.Admins,
        Kind = NotificationKind.ConnectionDown,
        Title = Short($"{name} svarer ikke", MaxTitleChars),
        Body = $"Statusjobbet fik en fejl. Se fejlen under {page}.",
        Url = url,
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"connection-down:{connectionId:N}:{checkedAt.Ticks}")
    };

    /// <summary>En ny mail i postkassen (step 20): afsenderen og emnet, og et klik åbner mailen. Teksten er fra mailen, men kun emnet.</summary>
    public static CreateNotificationDto NewMail(Guid userId, Guid mailId, string from, string subject) => new()
    {
        UserId = userId,
        Kind = NotificationKind.NewMail,
        Title = Short($"Ny mail fra {from}", MaxTitleChars),
        Body = Short(string.IsNullOrWhiteSpace(subject) ? "(intet emne)" : subject),
        Url = $"/Mail/Read/{mailId}",
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"mail:{mailId:N}")
    };

    /// <summary>Mange nye mails på én gang giver én notifikation, så brugeren ikke får en for hver.</summary>
    public static CreateNotificationDto NewMails(Guid userId, int count, DateTime at) => new()
    {
        UserId = userId,
        Kind = NotificationKind.NewMail,
        Title = $"{count} nye mails",
        Body = "Se dem under Mail.",
        Url = "/Mail",
        DedupeKey = string.Create(CultureInfo.InvariantCulture, $"mails:{at.Ticks}")
    };

    /// <summary>Push-beskeden. Påmindelser haster (Urgency: high).</summary>
    public static PushMessageDto Push(NotificationDto notification) => new()
    {
        Title = notification.Title,
        Body = notification.Body is null ? null : Short(notification.Body),
        Url = $"/Notifications/Open/{notification.Id}",
        Tag = notification.Id.ToString("N"),
        Urgent = notification.Kind == NotificationKind.Reminder
    };
}
