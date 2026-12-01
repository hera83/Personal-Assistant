namespace api.Services.LmStudio.Dtos.Models;

public class LoadedInstanceDto
{
    /// <summary>Instansens id: modellens key, eller key med et nummer, når samme model er indlæst flere gange.</summary>
    public string Id { get; set; } = string.Empty;

    public InstanceConfigDto? Config { get; set; }
}
