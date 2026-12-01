namespace api.Data.Models;

/// <summary>Hvor langt referatet er.</summary>
public enum MeetingReportStatus
{
    /// <summary>Venter på, at brugeren vælger, om mødet skal transskriberes igen først (Transskribér igen: Spørg).</summary>
    AwaitingDecision,

    /// <summary>Mødet optager stadig, og referatet holder kun forslagene under mødet (step 17). Får sin rigtige status, når mødet stopper.</summary>
    Live,

    /// <summary>I kø. Venter også, mens mødet transskriberes igen.</summary>
    Pending,

    Generating,
    Ready,
    Failed,

    /// <summary>Mødet har ingen transskription, så der er intet at lave referat af.</summary>
    Empty
}
