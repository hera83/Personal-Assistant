using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Repositories.AiServers.Dtos;

namespace api.Repositories.AiServers.Interfaces;

public interface IAiServerRepository
{
    Task<List<AiServerDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AiServerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Den dekrypterede forbindelse til adapteren, eller null.</summary>
    Task<AiServerConnectionDto?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<Guid>> GetActiveIdsAsync(CancellationToken cancellationToken = default);

    Task<AiServerDto> CreateAsync(CreateAiServerDto dto, CancellationToken cancellationToken = default);

    Task<AiServerDto?> UpdateAsync(Guid id, UpdateAiServerDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer resultatet af en test. Er status Ok, gemmes også det, serveren kan (null: alt, servertypen kan).</summary>
    Task<bool> UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? version, AiServerCapabilities? capabilities,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Serverens GPU'er og VRAM-indstillinger, eller null. GPU'erne ejes af serveren (repositories.md regel 4).</summary>
    Task<GpuProfileDto?> GetGpuProfileAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<GpuProfileDto>> GetGpuProfilesAsync(CancellationToken cancellationToken = default);

    /// <summary>Erstatter GPU'erne og gemmer indstillingerne. null, hvis serveren ikke findes.</summary>
    Task<GpuProfileDto?> UpdateGpuProfileAsync(Guid id, UpdateGpuProfileDto dto, CancellationToken cancellationToken = default);
}
