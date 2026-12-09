namespace api.Tools.ReminderCreating.Dtos;

public class CreatedReminderDto
{
    public Guid ReminderId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>I dansk tid som YYYY-MM-DDTHH:mm.</summary>
    public string DueAt { get; set; } = string.Empty;

    public string Weekday { get; set; } = string.Empty;
    public string Recurrence { get; set; } = string.Empty;

    /// <summary>Det, modellen skal sige til brugeren: at påmindelsen er oprettet, hvornår den kommer, og at den kommer som notifikation og push (step 93).</summary>
    public string Message { get; set; } = string.Empty;
}
