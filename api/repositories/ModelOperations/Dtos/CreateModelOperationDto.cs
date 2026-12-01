using api.Data.Models;

namespace api.Repositories.ModelOperations.Dtos;

public class CreateModelOperationDto
{
    public Guid AiServerId { get; set; }
    public ModelOperationKind Kind { get; set; }
    public string ModelName { get; set; } = string.Empty;
    public Guid? RequestedByUserId { get; set; }
}
