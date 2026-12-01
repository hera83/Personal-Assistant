namespace api.Data.Models;

/// <summary>
/// Et forslag under mødet (step 17): en beslutning eller opgave, som baggrundsjobbet fandt i transskriptionen, mens mødet optog. Bekræftede
/// punkter bliver i referatet, også når det laves igen, og afviste kommer aldrig med. Punkter fra referatet selv har ingen status (null).
/// </summary>
public enum LiveSuggestionStatus
{
    Suggested,
    Confirmed,
    Rejected
}
