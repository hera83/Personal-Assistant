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

    /// <summary>
    /// Projektet, et værktøj skal arbejde i (step 69): det nævnte (id, det samme navn, et navn, der sikkert ligner, eller en del af navnet, når kun ét
    /// projekt har den) eller, uden et navn, samtalens eller mødets projekt. Ellers fejlen til modellen (med spørgsmålet, når flere ligner).
    /// </summary>
    Task<ProjectTargetDto> TargetAsync(Guid userId, string? project, Guid? conversationId, Guid? meetingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Projektets indhold til værktøjet Vis projekt (step 69): projektbeskrivelsens sti (oprettet, hvis den mangler), noterne, opgaverne (åbne og
    /// færdige), filerne (højst maxFiles, de nyeste), møderne, leverancerne og antallet af samtaler. Null, når projektet ikke findes.
    /// </summary>
    Task<ProjectContentDto?> GetContentAsync(Guid userId, Guid projectId, int maxFiles, CancellationToken cancellationToken = default);

    /// <summary>
    /// Samtalens projekt til oplæsningen (step 69): projektets mappe med undermapper og projektbeskrivelsen (oprettet, hvis den mangler), eller null,
    /// når samtalen ikke hører til et projekt.
    /// </summary>
    Task<ProjectReadingScopeDto?> ReadingScopeAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Baggrundsjobbet (step 70, på tværs af brugere): én samtale i et projekt, der har stået stille i Projects:BriefIdleMinutes. Rollen Hukommelse
    /// læser projektbeskrivelsen og de nye beskeder, og punkterne lægges i afsnittene uden dubletter. false, når der ikke er noget at gøre, eller
    /// rollen mangler.
    /// </summary>
    Task<bool> ProcessNextBriefAsync(CancellationToken cancellationToken = default);
}
