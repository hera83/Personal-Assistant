using System.ComponentModel.DataAnnotations;
using api.Data.Models;

namespace api.Dtos.Notifications;

public class UpdateSettingsNotificationsRequestDto : IValidatableObject
{
    /// <summary>Typerne, der ikke skal give push: Reminder, ReportReady, MemorySuggestions, TaskDue, ModelOperation og ConnectionDown.</summary>
    public List<string> DisabledPushKinds { get; set; } = [];

    /// <summary>Stille timer i dansk tid. Begge eller ingen, og ikke ens.</summary>
    public TimeOnly? QuietHoursFrom { get; set; }

    public TimeOnly? QuietHoursTo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var kind in DisabledPushKinds.Where(x => !Enum.TryParse<NotificationKind>(x, ignoreCase: false, out var parsed) || !Enum.IsDefined(parsed)))
        {
            yield return new ValidationResult($"Typen {kind} findes ikke.", [nameof(DisabledPushKinds)]);
        }

        if (QuietHoursFrom.HasValue != QuietHoursTo.HasValue)
        {
            yield return new ValidationResult("Angiv både start og slut på de stille timer, eller ingen af dem.", [nameof(QuietHoursFrom)]);
        }
        else if (QuietHoursFrom is not null && QuietHoursFrom == QuietHoursTo)
        {
            yield return new ValidationResult("Start og slut på de stille timer må ikke være ens.", [nameof(QuietHoursFrom)]);
        }
    }
}
