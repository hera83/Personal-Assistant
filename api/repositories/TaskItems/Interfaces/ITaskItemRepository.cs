using api.Data.Models;
using api.Repositories.TaskItems.Dtos;

namespace api.Repositories.TaskItems.Interfaces;

/// <summary>Opgaverne (step 16: fra møder og referater). Bruger-ejet: alle metoder filtrerer på userId.</summary>
public interface ITaskItemRepository
{
    /// <summary>Mødets opgaver i rækkefølge: referatets først, så dem, brugeren har tilføjet.</summary>
    Task<List<TaskItemDto>> GetForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    Task<TaskItemDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Projektets egne opgaver og opgaverne fra projektets møder: de åbne først efter frist, så de løste (step 18).</summary>
    Task<List<TaskItemDto>> GetForProjectAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Brugerens åbne opgaver, dem med frist først efter frist (Overblik, step 18).</summary>
    Task<List<TaskItemDto>> GetOpenAsync(Guid userId, int take, CancellationToken cancellationToken = default);

    /// <summary>Jobbet (step 19): åbne opgaver med fristen på tværs af brugere, til "Opgave med frist i morgen".</summary>
    Task<List<DueTaskItemDto>> GetDueOnAsync(DateOnly dueDate, CancellationToken cancellationToken = default);

    /// <summary>Antallet af åbne opgaver pr. projekt, også dem fra projektets møder (step 18).</summary>
    Task<Dictionary<Guid, int>> CountOpenByProjectAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>En opgave, som brugeren tilføjer. Den kommer sidst i mødets liste.</summary>
    Task<TaskItemDto> CreateAsync(Guid userId, CreateTaskItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Referatets opgaver erstattes af de nye (et nyt referat). Opgaver, brugeren selv har tilføjet, bliver.</summary>
    Task ReplaceForReportAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks, CancellationToken cancellationToken = default);

    /// <summary>Mødets forslag under mødet (opgaverne) med status, i den rækkefølge, de blev fundet (step 17).</summary>
    Task<List<TaskItemDto>> GetLiveForMeetingAsync(Guid userId, Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>Nye forslag under mødet (opgaver) på referatet med status Suggested. Giver de gemte opgaver.</summary>
    Task<List<TaskItemDto>> AddLiveAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks,
        CancellationToken cancellationToken = default);

    /// <summary>Bekræfter (og gør besluttet) eller afviser et forslag under mødet, evt. med rettelser. null, når det ikke findes, eller det ikke er et forslag.</summary>
    Task<TaskItemDto?> UpdateLiveAsync(Guid userId, Guid id, LiveSuggestionStatus status, UpdateTaskItemDto? edit, CancellationToken cancellationToken = default);

    Task<TaskItemDto?> UpdateAsync(Guid userId, Guid id, UpdateTaskItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Afkrydsning: udført (med tidspunktet) eller ikke udført.</summary>
    Task<TaskItemDto?> SetDoneAsync(Guid userId, Guid id, bool done, DateTime now, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
