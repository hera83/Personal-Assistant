namespace api.Services.LocalAi.Dtos.Server;

/// <summary>GET /system: backends og de indlæste modeller.</summary>
public class SystemResponseDto
{
    public List<LoadedModelDto> LoadedModels { get; set; } = [];
}
