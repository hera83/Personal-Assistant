namespace api.Managers.AiServers.Dtos;

public enum StartOperationOutcome
{
    Success,
    ServerNotFound,

    /// <summary>Tillad modeladministration er slået fra på serveren.</summary>
    ManagementDisabled,

    /// <summary>Serverens adapter kan ikke handlingen.</summary>
    NotSupported,

    InvalidModelName,
    ModelNotOnServer,

    /// <summary>Modellen er aktiveret i appen og skal deaktiveres, før den kan slettes.</summary>
    ModelEnabled,

    /// <summary>Navnet til bekræftelse af sletningen passer ikke.</summary>
    ConfirmationMismatch,

    /// <summary>Der er allerede en operation i kø eller i gang for modellen.</summary>
    AlreadyActive
}
