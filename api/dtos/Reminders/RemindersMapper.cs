using api.Data.Models;
using api.Repositories.Reminders.Dtos;

namespace api.Dtos.Reminders;

public static class RemindersMapper
{
    public static T Fill<T>(this ReminderDto reminder, T target) where T : ReminderItemDto
    {
        target.Id = reminder.Id;
        target.Text = reminder.Text;
        target.DueAt = reminder.DueAt;
        target.Recurrence = reminder.Recurrence.ToString();
        target.Status = reminder.Status.ToString();
        target.LastFiredAt = reminder.LastFiredAt;
        target.Source = reminder.Source.ToString();
        target.CreatedAt = reminder.CreatedAt;
        return target;
    }

    public static CreateReminderDto ToCreateReminderDto(this CreateRemindersRequestDto request) => new()
    {
        Text = request.Text.Trim(),
        DueAt = Utc(request.DueAt!.Value),
        Recurrence = Recurrence(request.Recurrence),
        Source = ReminderSource.User
    };

    public static UpdateReminderDto ToUpdateReminderDto(this UpdateRemindersRequestDto request) => new()
    {
        Text = request.Text.Trim(),
        DueAt = Utc(request.DueAt!.Value),
        Recurrence = Recurrence(request.Recurrence)
    };

    /// <summary>Et tidspunkt uden tidszone regnes som UTC.</summary>
    public static DateTime Utc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static ReminderRecurrence Recurrence(string? value) =>
        string.IsNullOrEmpty(value) ? ReminderRecurrence.None : Enum.Parse<ReminderRecurrence>(value);
}
