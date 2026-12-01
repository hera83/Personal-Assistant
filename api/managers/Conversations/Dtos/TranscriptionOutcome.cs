namespace api.Managers.Conversations.Dtos;

public enum TranscriptionOutcome
{
    /// <summary>Teksten står i Text.</summary>
    Ok,

    /// <summary>Lyden var for kort, eller modellen hørte ingen ord.</summary>
    Empty,

    /// <summary>
    /// Modellen skrev noget, men det er ikke en besked fra brugeren: ekko af assistentens egen stemme, tekst på et andet sprog,
    /// en tekst, der gentager sig, eller tekstning (Reason). Klienten lytter videre, som ved Empty.
    /// </summary>
    Filtered,

    /// <summary>Rollen Tale ind er ikke sat.</summary>
    NoModel,

    /// <summary>Serveren til rollen Tale ind er slået fra.</summary>
    ServerInactive
}
