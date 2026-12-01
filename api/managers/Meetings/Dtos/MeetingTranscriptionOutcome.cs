namespace api.Managers.Meetings.Dtos;

public enum MeetingTranscriptionOutcome
{
    /// <summary>Gemt i transskriptionen.</summary>
    Ok,

    /// <summary>Ingen tale (fx en lyd eller en kommentar fra modellen).</summary>
    Empty,

    /// <summary>Rollen Tale ind mangler.</summary>
    NoModel,

    /// <summary>Serveren til Tale ind er slået fra.</summary>
    ServerInactive,

    NotFound
}
