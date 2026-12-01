namespace api.Managers.MeetingReports.Dtos;

public enum DeliverableOutcome
{
    Success,

    /// <summary>Mødet, samtalen eller leverancen findes ikke.</summary>
    NotFound,

    /// <summary>Mødet optager stadig.</summary>
    NotStopped,

    /// <summary>Mappen findes ikke, eller stien er ugyldig.</summary>
    InvalidFolder,

    /// <summary>Hverken eller både møde og samtale, eller ønskerne er for lange.</summary>
    Invalid,

    /// <summary>Leverancen er ikke fejlet, så den kan ikke prøves igen.</summary>
    NotFailed
}
