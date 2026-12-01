namespace api.Data.Models;

/// <summary>
/// En påmindelse (step 19): teksten, hvornår den skal komme (UTC), og om den gentages dagligt, ugentligt eller månedligt. Gentagelsen
/// regnes i dansk tid ud fra StartsAt, så klokkeslættet holder over skift til og fra sommertid. Bruger-ejet.
/// </summary>
public class Reminder : EntityBase
{
    public Guid UserId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Næste gang, påmindelsen kommer (UTC).</summary>
    public DateTime DueAt { get; set; }

    /// <summary>Første gang (UTC). Gentagelsen regnes herfra, så en månedlig påmindelse den 31. ikke glider.</summary>
    public DateTime StartsAt { get; set; }

    public ReminderRecurrence Recurrence { get; set; }
    public ReminderStatus Status { get; set; } = ReminderStatus.Active;
    public DateTime? LastFiredAt { get; set; }

    /// <summary>Oprettet af brugeren eller af assistenten (værktøjet Opret påmindelse).</summary>
    public ReminderSource Source { get; set; }
}
