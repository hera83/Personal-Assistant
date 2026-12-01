namespace api.Managers.MeetingReports.Dtos;

/// <summary>Udfaldet af en handling på et referat. Controlleren oversætter det til 404, 409 og 400.</summary>
public enum MeetingReportOutcome
{
    Success,
    NotFound,

    /// <summary>Mødet optager stadig, så der er intet referat endnu.</summary>
    NotStopped,

    /// <summary>Referatet eller transskriptionen laves lige nu, eller der ventes på brugerens valg.</summary>
    Busy,

    /// <summary>Mødet har ingen lyd (eller den ligger i papirkurven), så det kan ikke transskriberes igen.</summary>
    NoAudio,

    /// <summary>Rollen Transskription har ingen model, eller dens server er slået fra.</summary>
    NoTranscriptionModel,

    /// <summary>Mødet optager ikke længere, så et forslag under mødet kan ikke ændres (step 17).</summary>
    NotLive,

    Invalid
}
