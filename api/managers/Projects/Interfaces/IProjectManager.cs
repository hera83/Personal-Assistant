using api.Managers.Projects.Dtos;
using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects.Interfaces;

public interface IProjectManager
{
    /// <summary>Brugerens projekter med mappens sti og antal samtaler, møder og åbne opgaver.</summary>
    Task<List<ProjectSummaryDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Alt om projektet til projektsiden, eller null.</summary>
    Task<ProjectWorkspaceDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter projektet og mappen "Projekter/&lt;navn&gt;" (en mappe med navnet bruges, hvis den findes).</summary>
    Task<ProjectResultDto> CreateAsync(Guid userId, SaveProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter projektet. Et nyt navn omdøber også mappen, og en mappe, der er slettet, oprettes igen.</summary>
    Task<ProjectResultDto> UpdateAsync(Guid userId, Guid id, SaveProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>Lægger mappen i papirkurven og sletter projektet med noterne og projektets egne opgaver. Samtaler og møder bliver.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<ProjectNoteResultDto> AddNoteAsync(Guid userId, Guid projectId, string text, CancellationToken cancellationToken = default);

    Task<ProjectNoteResultDto> UpdateNoteAsync(Guid userId, Guid noteId, string text, CancellationToken cancellationToken = default);

    Task<bool> DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default);

    /// <summary>Knytter en samtale eller et møde til projektet, eller fjerner tilknytningen (projectId null).</summary>
    Task<ProjectOutcome> LinkAsync(Guid userId, Guid? projectId, Guid? conversationId, Guid? meetingId, CancellationToken cancellationToken = default);

    /// <summary>En opgave i projektet.</summary>
    Task<ProjectTaskResultDto> AddTaskAsync(Guid userId, Guid projectId, ProjectTaskDto dto, CancellationToken cancellationToken = default);

    Task<OverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Projekter, hvis navn, beskrivelse eller tags passer til teksten (alle uden tekst), de aktive først (værktøjet Find projekt).</summary>
    Task<List<ProjectSummaryDto>> FindAsync(Guid userId, string? query, int take, CancellationToken cancellationToken = default);

    /// <summary>Projektet ud fra id eller navn (også en del af navnet, når kun ét passer), eller null (værktøjerne).</summary>
    Task<ProjectDto?> ResolveAsync(Guid userId, string projectIdOrName, CancellationToken cancellationToken = default);

    /// <summary>Projektet, samtalen eller mødet hører til, eller null (værktøjerne).</summary>
    Task<ProjectDto?> ProjectOfAsync(Guid userId, Guid? conversationId, Guid? meetingId, CancellationToken cancellationToken = default);

    /// <summary>Projektet ud fra navnet, som brugeren sagde det (step 68): det samme navn, et, der sikkert ligner, eller forslag (ProjectNames).</summary>
    Task<ProjectNameResolutionDto> ResolveNameAsync(Guid userId, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Åbner projektet (step 68): knytter samtalen til det (når den er givet) og giver projektbeskrivelsen, de åbne opgaver, noterne og filerne.
    /// NotFound, når projektet eller samtalen ikke findes.
    /// </summary>
    Task<ProjectOpenResultDto> OpenAsync(Guid userId, Guid projectId, Guid? conversationId, CancellationToken cancellationToken = default);

    /// <summary>Opretter projektet med mappe og projektbeskrivelse og åbner det (step 68). Samme udfald som CreateAsync.</summary>
    Task<ProjectOpenResultDto> CreateAndOpenAsync(Guid userId, Guid? conversationId, string name, string? description,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tilføjer punkter til et afsnit i projektbeskrivelsen eller skriver afsnittet om (step 68). Den gamle tekst bliver en version.
    /// Invalid for et afsnit, der ikke findes, eller en tekst, der er tom eller for lang.
    /// </summary>
    Task<ProjectBriefUpdateResultDto> UpdateBriefAsync(Guid userId, Guid projectId, string section, string text, bool replace,
        CancellationToken cancellationToken = default);
}
