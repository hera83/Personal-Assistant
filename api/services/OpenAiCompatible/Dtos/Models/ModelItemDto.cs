namespace api.Services.OpenAiCompatible.Dtos.Models;

public class ModelItemDto
{
    public string Id { get; set; } = string.Empty;
    public string? OwnedBy { get; set; }
    public long? Created { get; set; }
}
