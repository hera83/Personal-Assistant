namespace api.Services.LmStudio.Dtos.Load;

/// <summary>POST /api/v1/models/unload: en indlæst instans.</summary>
public class UnloadModelRequestDto
{
    public string InstanceId { get; set; } = string.Empty;
}
