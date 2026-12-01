using api.Infrastructure.Connections;

namespace api.Repositories.AiServers.Dtos;

public class UpdateAiServerDto
{
    public string Name { get; set; } = string.Empty;
    public string ServerType { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public int RequestTimeoutSeconds { get; set; } = 120;
    public bool IsActive { get; set; } = true;
    public bool AllowModelManagement { get; set; }

    /// <summary>Behold, erstat eller ryd API-nøglen. Den gemte nøgle kan aldrig læses ud.</summary>
    public SecretChange ApiKeyChange { get; set; } = SecretChange.Keep;

    /// <summary>Den nye nøgle i klartekst, når ApiKeyChange er Replace.</summary>
    public string? NewApiKey { get; set; }
}
