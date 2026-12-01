using System.Net;
using api.Data.Models;
using api.Infrastructure.Connections;
using api.Managers.Notifications.Dtos;
using api.Managers.Notifications.Interfaces;
using api.Repositories.CalendarEvents.Interfaces;
using api.Repositories.KnownUsers.Interfaces;
using api.Repositories.NotificationSettings.Dtos;
using api.Repositories.NotificationSettings.Interfaces;
using api.Repositories.Notifications.Dtos;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.PushDevices.Dtos;
using api.Repositories.PushDevices.Interfaces;
using api.Repositories.Reminders.Interfaces;
using api.Repositories.TaskItems.Interfaces;
using api.Services.WebPush;
using api.Services.WebPush.Dtos.Push;
using api.Services.WebPush.Interfaces;

namespace api.Managers.Notifications;

/// <summary>
/// Notifikationer og påmindelser (step 19): jobbets gennemløb (påmindelser, frister i morgen, notifikationer til alle administratorer og
/// levering med push), oprydningen og Send test. Notifikationerne laves af de managers, hændelserne sker i, via repositoriet. Push til en
/// enhed, der fejler, stopper ikke de andre: fejlen logges og tælles på enheden (bevidst afvigelse fra services.md regel 14, api/.claude/CLAUDE.md).
/// </summary>
public class NotificationManager(
    INotificationRepository notifications,
    IReminderRepository reminders,
    ITaskItemRepository taskItems,
    ICalendarEventRepository calendarEvents,
    IKnownUserRepository knownUsers,
    INotificationSettingRepository notificationSettings,
    IPushDeviceRepository pushDevices,
    IWebPushService webPush,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<NotificationManager> logger) : INotificationManager
{
    /// <summary>Så mange push i træk må fejle for en enhed, før den slettes. Browseren melder sig igen, næste gang appen åbnes.</summary>
    public const int MaxPushFailures = 10;

    public const int DefaultRetentionDays = 60;

    /// <summary>Opgaver med frist i morgen giver en notifikation fra dette klokkeslæt i dansk tid.</summary>
    public static readonly TimeOnly TaskDueFrom = new(8, 0);

    private const int BatchSize = 100;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<NotificationRunDto> ProcessAsync(CancellationToken cancellationToken = default)
    {
        var now = Now;
        var run = new NotificationRunDto
        {
            RemindersFired = await FireRemindersAsync(now, cancellationToken),
            TasksDue = await NotifyTasksDueAsync(now, cancellationToken),
            EventReminders = await RemindEventsAsync(now, cancellationToken),
            FannedOut = await FanOutAsync(now, cancellationToken)
        };
        await DeliverAsync(now, run, cancellationToken);
        return run;
    }

    public async Task<int> CleanupAsync(CancellationToken cancellationToken = default)
    {
        var days = Math.Clamp(configuration.GetValue("Notifications:RetentionDays", DefaultRetentionDays), 1, 3650);
        var before = Now.AddDays(-days);
        var deleted = await notifications.DeleteOlderThanAsync(before, cancellationToken);
        deleted += await reminders.DeleteDoneBeforeAsync(before, cancellationToken);
        if (deleted > 0)
        {
            logger.LogInformation("Deleted {Count} notifications and finished reminders older than {Days} days", deleted, days);
        }

        return deleted;
    }

    public async Task<SendTestResultDto> SendTestAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var targets = await pushDevices.GetTargetsAsync(userId, cancellationToken);
        var result = new SendTestResultDto { Devices = targets.Count };
        var message = new PushMessageDto { Title = "Test af notifikationer", Body = "Push virker på denne enhed.", Url = "/Notifications", Tag = "test", Urgent = true };
        foreach (var target in targets)
        {
            // Nøglerne i konfigurationen (500 uden svar fra en push-tjeneste) går videre til GlobalExceptionHandler. Det er en fejl i opsætningen, ikke i enheden.
            try
            {
                if (await webPush.SendAsync(Subscription(target), message, cancellationToken) == SendPushResult.Expired)
                {
                    await pushDevices.DeleteExpiredAsync(target.Id, cancellationToken);
                    result.Expired++;
                    continue;
                }

                await pushDevices.RecordResultAsync(target.Id, true, Now, cancellationToken);
                result.Sent++;
            }
            catch (WebPushException ex) when (ex.UpstreamStatusCode is not null || ex.StatusCode != HttpStatusCode.InternalServerError)
            {
                await pushDevices.RecordResultAsync(target.Id, false, Now, cancellationToken);
                result.Failed++;
                result.Errors.Add(ex.Message);
            }
        }

        return result;
    }

    /// <summary>
    /// Giver notifikationen push? Typer, brugeren har slået fra, gør ikke, og i de stille timer kun påmindelser og påmindelser før aftaler,
    /// som brugeren selv har bedt om.
    /// </summary>
    public static bool WantsPush(NotificationSettingDto settings, NotificationKind kind, TimeOnly localTime) =>
        !settings.DisabledPushKinds.Contains(kind) &&
        (kind is NotificationKind.Reminder or NotificationKind.CalendarEvent || !QuietHours.IsQuiet(settings.QuietHoursFrom, settings.QuietHoursTo, localTime));

    private async Task<int> FireRemindersAsync(DateTime now, CancellationToken cancellationToken)
    {
        var due = await reminders.GetDueAsync(now, BatchSize, cancellationToken);
        foreach (var reminder in due)
        {
            await notifications.CreateAsync(NotificationTexts.Reminder(reminder), cancellationToken);
            await reminders.MarkFiredAsync(reminder.Id, now, ReminderSchedule.Next(reminder.StartsAt, reminder.Recurrence, now, time.LocalTimeZone),
                cancellationToken);
        }

        return due.Count;
    }

    /// <summary>
    /// Påmindelser før aftaler (step 21): forekomster, hvor tiden til påmindelsen er nået, men aftalen ikke er begyndt. Nøglen mod dubletter
    /// har forekomstens start, så hver forekomst kun giver én, også når jobbet kører igen før aftalen.
    /// </summary>
    private async Task<int> RemindEventsAsync(DateTime now, CancellationToken cancellationToken)
    {
        var created = 0;
        foreach (var occurrence in await calendarEvents.GetRemindersDueAsync(now, cancellationToken))
        {
            if (await notifications.CreateAsync(NotificationTexts.CalendarEvent(occurrence, now, time.LocalTimeZone), cancellationToken))
            {
                created++;
            }
        }

        return created;
    }

    private async Task<int> NotifyTasksDueAsync(DateTime now, CancellationToken cancellationToken)
    {
        var local = ReminderSchedule.ToLocal(now, time.LocalTimeZone);
        if (TimeOnly.FromDateTime(local) < TaskDueFrom)
        {
            return 0;
        }

        var created = 0;
        foreach (var task in await taskItems.GetDueOnAsync(DateOnly.FromDateTime(local).AddDays(1), cancellationToken))
        {
            if (await notifications.CreateAsync(NotificationTexts.TaskDue(task), cancellationToken))
            {
                created++;
            }
        }

        return created;
    }

    /// <summary>Notifikationer til alle administratorer bliver til én pr. administrator, api har set (KnownUsers).</summary>
    private async Task<int> FanOutAsync(DateTime now, CancellationToken cancellationToken)
    {
        var pending = (await notifications.GetUndeliveredAsync(BatchSize, cancellationToken)).Where(x => x.UserId is null).ToList();
        if (pending.Count == 0)
        {
            return 0;
        }

        var admins = await knownUsers.GetAdminIdsAsync(cancellationToken);
        var created = 0;
        foreach (var notification in pending)
        {
            foreach (var adminId in admins)
            {
                if (await notifications.CreateAsync(new CreateNotificationDto
                    {
                        UserId = adminId,
                        Audience = NotificationAudience.Admins,
                        Kind = notification.Kind,
                        Title = notification.Title,
                        Body = notification.Body,
                        Url = notification.Url,
                        DedupeKey = notification.DedupeKey
                    }, cancellationToken))
                {
                    created++;
                }
            }

            await notifications.SetDeliveredAsync(notification.Id, now, cancellationToken);
        }

        return created;
    }

    private async Task DeliverAsync(DateTime now, NotificationRunDto run, CancellationToken cancellationToken)
    {
        var pending = (await notifications.GetUndeliveredAsync(BatchSize, cancellationToken)).Where(x => x.UserId is not null).ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var localTime = TimeOnly.FromDateTime(ReminderSchedule.ToLocal(now, time.LocalTimeZone));
        var settingsByUser = new Dictionary<Guid, NotificationSettingDto>();
        var targetsByUser = new Dictionary<Guid, List<PushTargetDto>>();
        bool? pushAvailable = null;
        foreach (var notification in pending)
        {
            var userId = notification.UserId!.Value;

            // Leveret først: en push sendes højst én gang, også hvis api stopper midt i.
            await notifications.SetDeliveredAsync(notification.Id, now, cancellationToken);
            run.Delivered.Add(notification);

            if (!settingsByUser.TryGetValue(userId, out var settings))
            {
                settings = settingsByUser[userId] = await notificationSettings.GetAsync(userId, cancellationToken);
            }

            if (!WantsPush(settings, notification.Kind, localTime))
            {
                continue;
            }

            if (!targetsByUser.TryGetValue(userId, out var targets))
            {
                targets = targetsByUser[userId] = await pushDevices.GetTargetsAsync(userId, cancellationToken);
            }

            if (targets.Count == 0 || (pushAvailable ??= PushConfigured()) != true)
            {
                continue;
            }

            var message = NotificationTexts.Push(notification);
            foreach (var target in targets.ToList())
            {
                switch (await PushAsync(target, message, cancellationToken))
                {
                    case PushOutcome.Sent:
                        run.Pushed++;
                        break;
                    case PushOutcome.Removed:
                        targets.Remove(target);
                        break;
                }
            }
        }

        foreach (var userId in run.Delivered.Select(x => x.UserId!.Value).Distinct())
        {
            run.UnreadCounts[userId] = await notifications.CountUnreadAsync(userId, cancellationToken);
        }
    }

    /// <summary>Kan appen sende push? Nøglerne i konfigurationen eller Connections:EncryptionKey kan mangle. Så leveres notifikationerne kun i appen.</summary>
    private bool PushConfigured()
    {
        try
        {
            _ = webPush.PublicKey;
            return true;
        }
        catch (Exception ex) when (ex is WebPushException or ConnectionSecretException)
        {
            logger.LogWarning("Web Push is not available, notifications are only shown in the app: {Error}", ex.Message);
            return false;
        }
    }

    private enum PushOutcome
    {
        Sent,
        Failed,
        Removed
    }

    private async Task<PushOutcome> PushAsync(PushTargetDto target, PushMessageDto message, CancellationToken cancellationToken)
    {
        try
        {
            if (await webPush.SendAsync(Subscription(target), message, cancellationToken) == SendPushResult.Expired)
            {
                await pushDevices.DeleteExpiredAsync(target.Id, cancellationToken);
                logger.LogInformation("Push subscription {DeviceId} has expired and was removed", target.Id);
                return PushOutcome.Removed;
            }

            await pushDevices.RecordResultAsync(target.Id, true, Now, cancellationToken);
            target.FailureCount = 0;
            return PushOutcome.Sent;
        }
        catch (WebPushException ex)
        {
            // Beskeden har kun push-tjenestens vært, aldrig abonnementets adresse (logging.md regel 5).
            target.FailureCount++;
            logger.LogWarning("Push to device {DeviceId} failed with {StatusCode} ({Failures} in a row): {Error}",
                target.Id, (int)ex.StatusCode, target.FailureCount, ex.Message);
            if (target.FailureCount >= MaxPushFailures)
            {
                await pushDevices.DeleteExpiredAsync(target.Id, cancellationToken);
                logger.LogInformation("Push subscription {DeviceId} was removed after {Failures} failures in a row", target.Id, target.FailureCount);
                return PushOutcome.Removed;
            }

            await pushDevices.RecordResultAsync(target.Id, false, Now, cancellationToken);
            return PushOutcome.Failed;
        }
    }

    private static PushSubscriptionDto Subscription(PushTargetDto target) => new() { Endpoint = target.Endpoint, P256dh = target.P256dh, Auth = target.Auth };
}
