namespace api.Services.LiteLlm.Dtos.Models;

/// <summary>GET /v1/model/info: én række pr. deployment. Flere deployments kan have samme model_name.</summary>
public class ModelInfoResponseDto
{
    public List<DeploymentDto> Data { get; set; } = [];
}
