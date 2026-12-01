namespace api.Services.LocalAi.Dtos.Gallery;

/// <summary>Svaret på /models/apply, /models/import-uri og /models/delete/{name}: jobbets id og adresse.</summary>
public class JobStartedResponseDto
{
    public string Uuid { get; set; } = string.Empty;
    public string? Status { get; set; }
}
