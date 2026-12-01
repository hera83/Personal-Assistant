namespace api.Managers.Conversations.Dtos;

public enum TranscriptionOutcome
{
    /// <summary>Teksten står i Text.</summary>
    Ok,

    /// <summary>Lyden var for kort, eller modellen hørte ingen ord.</summary>
    Empty,

    /// <summary>Rollen Tale ind er ikke sat.</summary>
    NoModel,

    /// <summary>Serveren til rollen Tale ind er slået fra.</summary>
    ServerInactive
}
