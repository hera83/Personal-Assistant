namespace api.Services.LocalAi.Dtos.Backend;

/// <summary>Body til POST /backend/load og POST /backend/shutdown.</summary>
public class ModelNameRequestDto
{
    public string Model { get; set; } = string.Empty;
}
