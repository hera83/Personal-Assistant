namespace api.Services.LlamaCpp.Dtos.Router;

/// <summary>Body til POST /models/load, POST /models/unload og POST /models (download) i routertilstand.</summary>
public class RouterModelRequestDto
{
    public string Model { get; set; } = string.Empty;
}
