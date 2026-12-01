namespace api.Data.Models;

/// <summary>Typerne af notifikationer (step 19). Step 20 tilføjer ny mail, og step 21 aftaler.</summary>
public enum NotificationKind
{
    Reminder,
    ReportReady,
    MemorySuggestions,
    TaskDue,
    ModelOperation,
    ConnectionDown,

    /// <summary>En ny mail i assistentens postkasse (step 20).</summary>
    NewMail,

    /// <summary>Påmindelsen før en aftale i kalenderen (step 21).</summary>
    CalendarEvent
}
