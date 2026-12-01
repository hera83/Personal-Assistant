using api.Data.Models;
using api.Extensions;
using api.Repositories.CalendarEvents.Dtos;

namespace api.Repositories.CalendarEvents;

/// <summary>
/// Reglerne for en aftale (ren hjælper, step 21), som endpoints og værktøjerne bruger, så de giver samme fejl. Felterne har navnene fra
/// CalendarEventFieldsDto. Tiden til gentagelser og datoer regnes i dansk tid (zone).
/// </summary>
public static class CalendarEventRules
{
    public static List<(string Field, string Message)> Validate(CalendarEventFieldsDto dto, TimeZoneInfo zone)
    {
        var errors = new List<(string Field, string Message)>();
        var title = dto.Title?.Trim() ?? string.Empty;
        if (title.Length == 0)
        {
            errors.Add((nameof(dto.Title), "Skriv en titel."));
        }
        else if (title.Length > CalendarEventLimits.MaxTitleChars)
        {
            errors.Add((nameof(dto.Title), $"Titlen må højst være {CalendarEventLimits.MaxTitleChars} tegn."));
        }

        if (dto.Description?.Trim().Length > CalendarEventLimits.MaxDescriptionChars)
        {
            errors.Add((nameof(dto.Description), $"Beskrivelsen må højst være {CalendarEventLimits.MaxDescriptionChars} tegn."));
        }

        if (dto.Location?.Trim().Length > CalendarEventLimits.MaxLocationChars)
        {
            errors.Add((nameof(dto.Location), $"Stedet må højst være {CalendarEventLimits.MaxLocationChars} tegn."));
        }

        DateOnly? firstDate = null;
        int? lengthDays = null;
        if (dto.IsAllDay)
        {
            if (dto.StartDate is not { } start)
            {
                errors.Add((nameof(dto.StartDate), "Vælg den første dag."));
            }
            else if (dto.EndDate is not { } end)
            {
                errors.Add((nameof(dto.EndDate), "Vælg den sidste dag."));
            }
            else if (end < start)
            {
                errors.Add((nameof(dto.EndDate), "Den sidste dag må ikke være før den første."));
            }
            else if (end.DayNumber - start.DayNumber + 1 > CalendarEventLimits.MaxAllDayDays)
            {
                errors.Add((nameof(dto.EndDate), $"En heldagsaftale må højst vare {CalendarEventLimits.MaxAllDayDays} dage."));
            }
            else
            {
                firstDate = start;
                lengthDays = end.DayNumber - start.DayNumber + 1;
            }
        }
        else if (dto.StartsAt is not { } start)
        {
            errors.Add((nameof(dto.StartsAt), "Vælg, hvornår aftalen begynder."));
        }
        else if (dto.EndsAt is not { } end)
        {
            errors.Add((nameof(dto.EndsAt), "Vælg, hvornår aftalen slutter."));
        }
        else if (end <= start)
        {
            errors.Add((nameof(dto.EndsAt), "Aftalen skal slutte, efter den begynder."));
        }
        else if (end - start > CalendarEventLimits.MaxDuration)
        {
            errors.Add((nameof(dto.EndsAt), "En aftale med klokkeslæt må højst vare 14 dage. Brug en heldagsaftale til længere perioder."));
        }
        else
        {
            firstDate = DateOnly.FromDateTime(TimeZoneHelper.ToLocal(start, zone));
            lengthDays = (int)Math.Ceiling((end - start).TotalDays);
        }

        if (firstDate is { } first)
        {
            if (first.Year is < CalendarEventLimits.MinYear or > CalendarEventLimits.MaxYear)
            {
                errors.Add((dto.IsAllDay ? nameof(dto.StartDate) : nameof(dto.StartsAt), "Vælg en dato mellem år 1900 og 2200."));
            }

            if (dto.Recurrence != CalendarRecurrence.None && dto.RecurrenceUntil is { } until && until < first)
            {
                errors.Add((nameof(dto.RecurrenceUntil), "Gentagelsen må ikke slutte, før aftalen begynder første gang."));
            }
            else if (dto.Recurrence != CalendarRecurrence.None && dto.RecurrenceUntil?.Year > CalendarEventLimits.MaxYear)
            {
                errors.Add((nameof(dto.RecurrenceUntil), "Vælg en slutdato senest i år 2200, eller lad den være tom."));
            }

            if (dto.Recurrence != CalendarRecurrence.None && lengthDays > IntervalDays(dto.Recurrence))
            {
                errors.Add((dto.IsAllDay ? nameof(dto.EndDate) : nameof(dto.EndsAt), "En aftale, der gentages, må ikke vare længere end tiden til næste gang."));
            }
        }

        // En heldagsaftale begynder kl. 0.00, så en påmindelse før den ville komme om natten.
        if (dto.IsAllDay && dto.ReminderMinutes is not null)
        {
            errors.Add((nameof(dto.ReminderMinutes), "En heldagsaftale har ingen påmindelse."));
        }
        else if (dto.ReminderMinutes is { } minutes && minutes is < 0 or > CalendarEventLimits.MaxReminderMinutes)
        {
            errors.Add((nameof(dto.ReminderMinutes), "Påmindelsen skal være mellem 0 minutter og en uge før."));
        }

        return errors;
    }

    private static int IntervalDays(CalendarRecurrence recurrence) => recurrence switch
    {
        CalendarRecurrence.Daily => 1,
        CalendarRecurrence.Weekly => 7,
        CalendarRecurrence.Monthly => 28,
        _ => 365
    };
}
