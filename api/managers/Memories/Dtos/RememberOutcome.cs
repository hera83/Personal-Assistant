namespace api.Managers.Memories.Dtos;

/// <summary>Udfaldet af Husk.</summary>
public enum RememberOutcome
{
    /// <summary>Gemt og bruges fra nu af.</summary>
    Saved,

    /// <summary>Samtalen har fået indhold udefra: gemt som forslag, som brugeren skal godkende på siden Hukommelse.</summary>
    Suggested,

    /// <summary>Det huskes allerede.</summary>
    AlreadyKnown,

    /// <summary>Det er allerede foreslået og venter på brugeren.</summary>
    AlreadySuggested,

    /// <summary>Læring og hukommelse er slået fra.</summary>
    Disabled,
    Empty,
    TooLong
}
