namespace api.Repositories.ApiKeys.Dtos;

public class UpdateApiKeyDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool CanActOnBehalfOfUsers { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
