using api.Data.Models;
using api.Infrastructure.AiAdapters;

namespace api.Repositories.AiServers.Dtos;

/// <summary>En AI-server til visning. Indeholder aldrig API-nøglen, kun om der er en.</summary>
public class AiServerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public bool HasApiKey { get; set; }
    public int RequestTimeoutSeconds { get; set; }
    public bool IsActive { get; set; }
    public bool AllowModelManagement { get; set; }
    public ConnectionStatus LastStatus { get; set; }
    public string? LastStatusMessage { get; set; }
    public DateTime? LastCheckedAt { get; set; }
    public string? Version { get; set; }

    /// <summary>Det, serveren kan ifølge seneste vellykkede Test forbindelse. null: alt, servertypen kan.</summary>
    public AiServerCapabilities? DetectedCapabilities { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
