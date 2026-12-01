using api.Repositories.AiServerModels.Dtos;

namespace api.Repositories.AiServerModels.Interfaces;

public interface IAiServerModelRepository
{
    Task<List<AiServerModelDto>> GetForServerAsync(Guid aiServerId, CancellationToken cancellationToken = default);

    /// <summary>Alle aktiverede modeller på alle servere (til modelrollerne).</summary>
    Task<List<AiServerModelDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> FindAsync(Guid aiServerId, string name, CancellationToken cancellationToken = default);

    /// <summary>Aktiverer modellen. null, hvis den allerede er aktiveret.</summary>
    Task<AiServerModelDto?> CreateAsync(CreateAiServerModelDto dto, CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> UpdateAsync(Guid id, UpdateAiServerModelDto dto, CancellationToken cancellationToken = default);

    Task<AiServerModelDto?> UpdateMetadataAsync(Guid id, UpdateAiServerModelMetadataDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer det målte VRAM-forbrug ved et kontekstvindue (kalibrering). false, hvis modellen ikke findes.</summary>
    Task<bool> SaveMeasurementAsync(Guid id, long vramBytes, int contextLength, CancellationToken cancellationToken = default);

    /// <summary>Deaktiverer modellen (sletter rækken).</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
