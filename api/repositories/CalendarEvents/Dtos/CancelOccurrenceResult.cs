namespace api.Repositories.CalendarEvents.Dtos;

/// <summary>Udfaldet af at aflyse én forekomst af en gentaget aftale.</summary>
public enum CancelOccurrenceResult
{
    Cancelled,
    NotFound,

    /// <summary>Aftalen gentages ikke, eller den har ingen forekomst den dag.</summary>
    NoOccurrence
}
