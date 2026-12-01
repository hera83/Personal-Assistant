using api.Data.Models;
using api.Repositories.McpServers.Dtos;

namespace api.Repositories.McpServers.Interfaces;

public interface IMcpServerRepository
{
    Task<List<McpServerDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<McpServerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Findes navnet på en anden server? Uden forskel på store og små bogstaver.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);

    Task<McpServerDto> CreateAsync(CreateMcpServerDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter serveren. null, hvis den ikke findes.</summary>
    Task<McpServerDto?> UpdateAsync(Guid id, UpdateMcpServerDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter serveren med dens værktøjer. false, hvis den ikke findes.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Den dekrypterede forbindelse, eller null. Må aldrig logges eller sendes ud.</summary>
    Task<McpServerConnectionDto?> GetConnectionAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Id'erne på de aktive servere (statusjobbet).</summary>
    Task<List<Guid>> GetActiveIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gemmer resultatet af en test. En fejl ændrer hverken serverens navn eller version. false, hvis serveren ikke findes.</summary>
    Task<bool> UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? serverName, string? version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer serverens værktøjsliste: nye værktøjer kommer til (ikke aktiveret), værktøjer, der mangler, markeres som væk, og et aktiveret
    /// værktøj, hvor serveren har ændret beskrivelsen eller skemaet, slås fra, til administratoren aktiverer det igen. null, hvis serveren
    /// ikke findes.
    /// </summary>
    Task<SyncMcpToolsResultDto?> SyncToolsAsync(Guid id, List<McpToolDefinitionDto> tools, CancellationToken cancellationToken = default);

    /// <summary>Serverens værktøjer sorteret efter navn, også dem, der er væk. null, hvis serveren ikke findes.</summary>
    Task<List<McpServerToolDto>?> GetToolsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gemmer administratorens valg for serverens værktøjer. Ukendte id'er springes over. null, hvis serveren ikke findes.</summary>
    Task<List<McpServerToolDto>?> UpdateToolsAsync(Guid id, List<UpdateMcpToolDto> tools, CancellationToken cancellationToken = default);

    /// <summary>De værktøjer, assistenten må bruge: aktiveret, i serverens seneste liste og på en aktiv server.</summary>
    Task<List<EnabledMcpToolDto>> GetEnabledToolsAsync(CancellationToken cancellationToken = default);

    /// <summary>Forbindelsen og navnet til et kald af værktøjet, eller null, hvis det ikke må bruges (længere).</summary>
    Task<McpToolCallTargetDto?> GetCallTargetAsync(Guid toolId, CancellationToken cancellationToken = default);
}
