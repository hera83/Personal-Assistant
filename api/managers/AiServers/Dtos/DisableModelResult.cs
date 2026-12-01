namespace api.Managers.AiServers.Dtos;

public enum DisableModelResult
{
    Disabled,
    NotFound,

    /// <summary>Modellen bruges i en modelrolle og skal først fjernes fra rollen.</summary>
    InUse
}
