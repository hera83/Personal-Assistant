namespace api.Repositories.SpeechAbbreviations.Dtos;

/// <summary>Udfaldet af at oprette eller rette en forkortelse.</summary>
public enum SaveSpeechAbbreviationOutcome
{
    Success,

    /// <summary>Forkortelsen findes ikke (kun ved rettelse).</summary>
    NotFound,

    /// <summary>Brugeren har allerede en forkortelse med samme stavemåde (uden forskel på store og små bogstaver).</summary>
    Conflict
}
