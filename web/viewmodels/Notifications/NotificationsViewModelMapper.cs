using System.Globalization;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Notifications;

namespace web.ViewModels.Notifications;

public static class NotificationsViewModelMapper
{
    /// <summary>Typerne, der kan give push, med navn og forklaring. De to sidste kun for administratorer.</summary>
    public static readonly (string Kind, string Name, string Hint, bool AdminOnly)[] Kinds =
    [
        ("Reminder", "Påmindelser", "Kommer også i de stille timer.", false),
        ("CalendarEvent", "Aftaler", "Før en aftale i kalenderen, når den har en påmindelse. Kommer også i de stille timer.", false),
        ("ReportReady", "Referater", "Når referatet af et møde er klar.", false),
        ("TaskDue", "Frister", "Dagen før en opgaves frist, fra kl. 8.", false),
        ("MemorySuggestions", "Forslag til hukommelsen", "Højst én om dagen.", false),
        ("NewMail", "Nye mails", "Når der kommer en ny mail i assistentens postkasse (kun ejeren).", false),
        ("ModelOperation", "Modeller", "Når en model er hentet eller opdateret, eller når det fejlede.", true),
        ("ConnectionDown", "Forbindelser", "Når en AI-server, websøgningen, en MCP-server eller postkassen holder op med at svare.", true)
    ];

    /// <summary>Typens navn og ikon på listen.</summary>
    public static (string Name, string Icon) KindInfo(string kind) => kind switch
    {
        "Reminder" => ("Påmindelse", "bell"),
        "ReportReady" => ("Referat", "file-text"),
        "TaskDue" => ("Frist", "square-check"),
        "MemorySuggestions" => ("Hukommelse", "brain"),
        "ModelOperation" => ("Modeller", "server"),
        "ConnectionDown" => ("Forbindelse", "plug-zap"),
        "NewMail" => ("Mail", "mail"),
        "CalendarEvent" => ("Aftale", "calendar-days"),
        _ => ("Notifikation", "bell")
    };

    public static IndexNotificationsViewModel ToIndexNotificationsViewModel(this NotificationListDto list, DateTime nowUtc, string? message, string? error) => new()
    {
        Items = list.Items.Select(x =>
        {
            var (name, icon) = KindInfo(x.Kind);
            return new NotificationItemViewModel
            {
                Id = x.Id,
                Kind = x.Kind,
                KindName = name,
                Icon = icon,
                Title = x.Title,
                Body = x.Body,
                TimeText = x.CreatedAt.ToMessageTimeDisplay(nowUtc),
                IsRead = x.ReadAt is not null,
                ForAdmins = x.ForAdmins
            };
        }).ToList(),
        UnreadCount = list.UnreadCount,
        Message = message,
        Error = error
    };

    public static CountNotificationsViewModel ToCountNotificationsViewModel(this UnreadCountDto count) => new() { UnreadCount = count.UnreadCount };

    public static SettingsNotificationsViewModel ToSettingsNotificationsViewModel(this NotificationSettingsDto settings, List<PushDeviceDto> devices, bool isAdmin,
        DateTime nowUtc, string? message, string? error) => new()
    {
        Kinds = KindsFor(isAdmin, kind => !settings.DisabledPushKinds.Contains(kind)),
        QuietHours = settings.QuietHoursFrom is not null && settings.QuietHoursTo is not null,
        QuietHoursFrom = (settings.QuietHoursFrom ?? new TimeOnly(22, 0)).ToString("HH:mm", CultureInfo.InvariantCulture),
        QuietHoursTo = (settings.QuietHoursTo ?? new TimeOnly(7, 0)).ToString("HH:mm", CultureInfo.InvariantCulture),
        Devices = Devices(devices, nowUtc),
        SavedText = settings.UpdatedAt is { } saved ? $"Sidst gemt {saved.ToLocalDisplay()}" : null,
        Message = message,
        Error = error
    };

    /// <summary>Fylder det, formularen ikke sender (navnene, forklaringerne og enhederne), når den vises igen med en fejl.</summary>
    public static SettingsNotificationsViewModel WithDisplay(this SettingsNotificationsViewModel model, List<PushDeviceDto> devices, bool isAdmin, DateTime nowUtc,
        string? savedText)
    {
        var chosen = model.Kinds.GroupBy(x => x.Kind).ToDictionary(x => x.Key, x => x.Last().Push);
        model.Kinds = KindsFor(isAdmin, kind => !chosen.TryGetValue(kind, out var push) || push);
        model.Devices = Devices(devices, nowUtc);
        model.SavedText = savedText;
        return model;
    }

    /// <summary>Tjekker de stille timer: begge klokkeslæt, når de er slået til, og ikke ens. Giver feltet med fejlen og beskeden.</summary>
    public static (string Field, string Message)? QuietHoursError(this SettingsNotificationsViewModel model)
    {
        if (!model.QuietHours)
        {
            return null;
        }

        if (ParseTime(model.QuietHoursFrom) is not { } from)
        {
            return (nameof(model.QuietHoursFrom), "Vælg, hvornår de stille timer begynder.");
        }

        if (ParseTime(model.QuietHoursTo) is not { } to)
        {
            return (nameof(model.QuietHoursTo), "Vælg, hvornår de stille timer slutter.");
        }

        return from == to ? (nameof(model.QuietHoursTo), "De stille timer skal slutte på et andet klokkeslæt, end de begynder.") : null;
    }

    public static SaveNotificationSettingsRequestDto ToSaveNotificationSettingsRequestDto(this SettingsNotificationsViewModel model, bool isAdmin) => new()
    {
        DisabledPushKinds = model.Kinds
            .Where(x => !x.Push && Kinds.Any(k => k.Kind == x.Kind && (isAdmin || !k.AdminOnly)))
            .Select(x => x.Kind)
            .Distinct()
            .ToList(),
        QuietHoursFrom = model.QuietHours ? ParseTime(model.QuietHoursFrom) : null,
        QuietHoursTo = model.QuietHours ? ParseTime(model.QuietHoursTo) : null
    };

    public static PushConfigNotificationsViewModel ToPushConfigNotificationsViewModel(this PushConfigDto config) => new() { PublicKey = config.PublicKey };

    public static RegisterPushDeviceRequestDto ToRegisterPushDeviceRequestDto(this RegisterDeviceNotificationsViewModel model) => new()
    {
        Endpoint = model.Endpoint.Trim(),
        P256dh = model.P256dh.Trim(),
        Auth = model.Auth.Trim(),
        Name = string.IsNullOrWhiteSpace(model.Name) ? null : model.Name.Trim()
    };

    public static RegisterDeviceResultNotificationsViewModel ToRegisterDeviceResultNotificationsViewModel(bool ok, string? message = null) =>
        new() { Ok = ok, Message = message };

    public static UnregisterPushDeviceRequestDto ToUnregisterPushDeviceRequestDto(this UnregisterDeviceNotificationsViewModel model) => new() { Endpoint = model.Endpoint.Trim() };

    public static UnregisterDeviceResultNotificationsViewModel ToUnregisterDeviceResultNotificationsViewModel(bool ok) => new() { Ok = ok };

    /// <summary>Beskeden efter Send test: hvor mange enheder fik den, og hvad der gik galt.</summary>
    public static (string? Message, string? Error) ToSendTestMessage(this SendTestPushResultDto result)
    {
        if (result.Devices == 0)
        {
            return (null, "Ingen enheder har push slået til. Slå push til på denne enhed først.");
        }

        var parts = new List<string> { result.Devices == 1 ? $"Testen er sendt til {result.Sent} af 1 enhed." : $"Testen er sendt til {result.Sent} af {result.Devices} enheder." };
        if (result.Expired > 0)
        {
            parts.Add(result.Expired == 1 ? "1 enhed var udløbet og er fjernet." : $"{result.Expired} enheder var udløbet og er fjernet.");
        }

        if (result.Failed > 0)
        {
            parts.Add(result.Errors.FirstOrDefault() is { } first ? $"{result.Failed} fejlede: {first}" : $"{result.Failed} fejlede.");
        }

        var text = string.Join(" ", parts);
        return result.Sent > 0 ? (text, null) : (null, text);
    }

    private static List<PushKindViewModel> KindsFor(bool isAdmin, Func<string, bool> push) =>
        Kinds.Where(x => isAdmin || !x.AdminOnly)
            .Select(x => new PushKindViewModel { Kind = x.Kind, Name = x.Name, Hint = x.Hint, Push = push(x.Kind) })
            .ToList();

    private static List<PushDeviceViewModel> Devices(List<PushDeviceDto> devices, DateTime nowUtc) => devices.Select(x => new PushDeviceViewModel
    {
        Id = x.Id,
        Name = x.Name,
        EndpointHash = x.EndpointHash,
        AddedText = $"Tilføjet {x.CreatedAt.ToLocalDisplay()}",
        StatusText = x.FailureCount switch
        {
            1 => "Den seneste push fejlede",
            > 1 => $"De seneste {x.FailureCount} push fejlede",
            _ => x.LastSuccessAt is { } last ? $"Sidst sendt {last.ToMessageTimeDisplay(nowUtc)}" : "Ingen push endnu"
        },
        Failing = x.FailureCount > 0
    }).ToList();

    private static TimeOnly? ParseTime(string? value) =>
        TimeOnly.TryParseExact(value?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
}
