namespace api.Managers.AiServers.Dtos;

/// <summary>Udfaldet af en handling på en model på serveren, fx fjern fra VRAM.</summary>
public enum ModelActionResult
{
    Success,
    ServerNotFound,

    /// <summary>Tillad modeladministration er slået fra på serveren.</summary>
    ManagementDisabled,

    /// <summary>Serverens adapter kan ikke handlingen.</summary>
    NotSupported
}
