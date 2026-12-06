using api.Repositories.Projects.Dtos;

namespace api.Repositories.Projects.Interfaces;

public interface IProjectRepository
{
    /// <summary>Brugerens projekter sorteret efter navn.</summary>
    Task<List<ProjectDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<ProjectDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Om brugeren har et andet projekt med navnet uden forskel på store og små bogstaver (også æ, ø og å).</summary>
    Task<bool> NameTakenAsync(Guid userId, string name, Guid? exceptId = null, CancellationToken cancellationToken = default);

    Task<ProjectDto> CreateAsync(Guid userId, CreateProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter projektet, eller null, når det ikke findes.</summary>
    Task<ProjectDto?> UpdateAsync(Guid userId, Guid id, UpdateProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sætter projektbeskrivelsens fil (step 66). False, når projektet ikke findes.</summary>
    Task<bool> SetBriefFileAsync(Guid userId, Guid id, Guid? fileId, CancellationToken cancellationToken = default);

    /// <summary>Sletter projektet med noterne og projektets egne opgaver. Samtaler og møder mister kun tilknytningen (databasen).</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Projektets noter, nyeste først.</summary>
    Task<List<ProjectNoteDto>> GetNotesAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>En ny note, eller null, når projektet ikke findes.</summary>
    Task<ProjectNoteDto?> AddNoteAsync(Guid userId, Guid projectId, string text, CancellationToken cancellationToken = default);

    Task<ProjectNoteDto?> UpdateNoteAsync(Guid userId, Guid noteId, string text, CancellationToken cancellationToken = default);

    Task<bool> DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default);

    /// <summary>Sletter alle brugerens projekter med noterne (managers/UserData/).</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
