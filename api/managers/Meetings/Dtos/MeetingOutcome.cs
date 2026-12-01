namespace api.Managers.Meetings.Dtos;

/// <summary>De forventede udfald for møder (managers.md regel 5).</summary>
public enum MeetingOutcome
{
    Success,
    NotFound,

    /// <summary>Ugyldige felter. Fejlen står i Error og feltet i Field.</summary>
    Invalid,

    /// <summary>Brugeren har ikke bekræftet, at deltagerne er informeret om optagelsen.</summary>
    ConsentMissing,

    /// <summary>Mødet optager lige nu, så det kan ikke slettes, og lyden kan ikke slettes.</summary>
    Recording,

    /// <summary>Optagelsen er stoppet og kan ikke startes igen.</summary>
    Stopped,

    /// <summary>Mødet har ingen lyd (eller den er slettet).</summary>
    NoAudio
}
