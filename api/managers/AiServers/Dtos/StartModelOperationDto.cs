using api.Data.Models;

namespace api.Managers.AiServers.Dtos;

public class StartModelOperationDto
{
    public ModelOperationKind Kind { get; set; }
    public string ModelName { get; set; } = string.Empty;

    /// <summary>Modellens navn skrevet igen. Kræves ved sletning (aiservers.md regel 10).</summary>
    public string? ConfirmModelName { get; set; }

    public Guid? RequestedByUserId { get; set; }
}
