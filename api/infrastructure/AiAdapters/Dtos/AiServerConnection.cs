namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Forbindelsen til én AI-server, givet med ved hvert kald (aiservers.md regel 3). Indeholder nøglen i klartekst og må aldrig logges.</summary>
public sealed record AiServerConnection(string BaseUrl, string? ApiKey, int RequestTimeoutSeconds);
