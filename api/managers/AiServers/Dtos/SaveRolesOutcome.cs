namespace api.Managers.AiServers.Dtos;

public enum SaveRolesOutcome
{
    Success,

    /// <summary>En eller flere roller er ugyldige. Fejlene står pr. rolle.</summary>
    Invalid
}
