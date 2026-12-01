using api.Data.Models;
using api.Repositories.WebSearchProviders.Dtos;

namespace api.Repositories.WebSearchProviders.Interfaces;

/// <summary>Søgetjenesten til websøgning, højst én, med krypteret nøgle og status (Documents/WebSearchProviders.md).</summary>
public interface IWebSearchProviderRepository
{
    Task<WebSearchProviderDto?> GetAsync(CancellationToken cancellationToken = default);
    Task<WebSearchProviderDto> SaveAsync(SaveWebSearchProviderDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(CancellationToken cancellationToken = default);
    Task<WebSearchConnectionDto?> GetConnectionAsync(CancellationToken cancellationToken = default);
    Task<bool> UpdateStatusAsync(ConnectionStatus status, string? message, string? version, CancellationToken cancellationToken = default);
}
