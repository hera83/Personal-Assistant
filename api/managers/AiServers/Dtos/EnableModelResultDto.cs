using api.Repositories.AiServerModels.Dtos;

namespace api.Managers.AiServers.Dtos;

public class EnableModelResultDto
{
    public EnableModelOutcome Outcome { get; set; }
    public AiServerModelDto? Model { get; set; }
}
