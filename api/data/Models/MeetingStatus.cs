namespace api.Data.Models;

/// <summary>Hvor et møde er (step 15). Gemmes som tekst.</summary>
public enum MeetingStatus
{
    /// <summary>Oprettet med samtykke, men optagelsen er ikke startet.</summary>
    Ready,

    /// <summary>Optager.</summary>
    Recording,

    /// <summary>Optagelsen holder pause.</summary>
    Paused,

    /// <summary>Optagelsen er stoppet, og lyden og transskriptionen ligger i mødets mappe.</summary>
    Stopped
}
