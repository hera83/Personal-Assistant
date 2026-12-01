namespace api.Services.LiteLlm.Dtos.Models;

/// <summary>En deployment. litellm_params bruges ikke (de kan indeholde upstream-adresser).</summary>
public class DeploymentDto
{
    public string ModelName { get; set; } = string.Empty;
    public DeploymentModelInfoDto? ModelInfo { get; set; }
}
