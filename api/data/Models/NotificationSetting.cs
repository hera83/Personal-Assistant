namespace api.Data.Models;

/// <summary>
/// En brugers valg for notifikationer (step 19): hvilke typer der ikke giver push, og stille timer (dansk tid), hvor der ikke sendes push.
/// Én række pr. bruger, som oprettes, første gang brugeren gemmer. Indtil da giver alle typer push, og der er ingen stille timer.
/// </summary>
public class NotificationSetting : EntityBase
{
    public Guid UserId { get; set; }

    /// <summary>Typerne, der ikke giver push (en JSON-kolonne med navnene på NotificationKind).</summary>
    public List<string> DisabledPushKinds { get; set; } = [];

    public TimeOnly? QuietHoursFrom { get; set; }
    public TimeOnly? QuietHoursTo { get; set; }
}
