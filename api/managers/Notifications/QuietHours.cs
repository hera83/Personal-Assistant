namespace api.Managers.Notifications;

/// <summary>
/// Stille timer (ren hjælper, step 19): i tidsrummet giver notifikationer ikke push, undtagen påmindelser. Tiden er dansk tid, og tidsrummet
/// kan gå over midnat (22.00-07.00). Uden start og slut, eller med samme start og slut, er der ingen stille timer.
/// </summary>
public static class QuietHours
{
    public static bool IsQuiet(TimeOnly? from, TimeOnly? to, TimeOnly now)
    {
        if (from is not { } start || to is not { } end || start == end)
        {
            return false;
        }

        return start < end ? now >= start && now < end : now >= start || now < end;
    }
}
