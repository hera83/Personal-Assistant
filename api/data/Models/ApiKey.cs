namespace api.Data.Models;

public class ApiKey : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>Nøglen må sende x-user-id og x-user-role og handle på vegne af brugere (web).</summary>
    public bool CanActOnBehalfOfUsers { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
}
