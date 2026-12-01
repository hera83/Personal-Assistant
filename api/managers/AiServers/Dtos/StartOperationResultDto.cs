using api.Repositories.ModelOperations.Dtos;

namespace api.Managers.AiServers.Dtos;

public class StartOperationResultDto
{
    public StartOperationOutcome Outcome { get; set; }
    public ModelOperationDto? Operation { get; set; }
}
