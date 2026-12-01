namespace api.Managers.AiServers.Dtos;

public enum DeleteAiServerResult
{
    Deleted,
    NotFound,

    /// <summary>Serveren har en modeloperation i kø eller i gang. Den skal annulleres eller afsluttes først.</summary>
    OperationActive,

    /// <summary>En model på serveren bruges i en modelrolle.</summary>
    UsedByRole
}
