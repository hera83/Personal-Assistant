namespace api.Dtos.Keys;

public class CreateKeysResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Den rå nøgle. Vises kun her og kan ikke hentes igen.</summary>
    public string Key { get; set; } = string.Empty;

    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool CanActOnBehalfOfUsers { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
