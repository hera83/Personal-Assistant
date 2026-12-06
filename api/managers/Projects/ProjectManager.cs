using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Managers.Documents;
using api.Managers.MeetingReports;
using api.Managers.Projects.Dtos;
using api.Managers.Projects.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.Conversations.Interfaces;
using api.Repositories.Deliverables.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Meetings.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.Projects.Dtos;
using api.Repositories.Projects.Interfaces;
using api.Repositories.TaskItems.Dtos;
using api.Repositories.TaskItems.Interfaces;

namespace api.Managers.Projects;

/// <summary>
/// Projekter som arbejdsrum (step 18): projektet med mappen "Projekter/&lt;navn&gt;", noterne, samtalerne og møderne, der er knyttet til
/// det, opgaverne (projektets egne og dem fra projektets møder) og leverancerne fra projektets møder og samtaler. Ingen transaktioner på
/// tværs af repositories: mappen oprettes, før projektet gemmes, og lægges i papirkurven, før projektet slettes, så en handling, der stopper
/// midt i, kan gentages.
/// </summary>
public partial class ProjectManager(
    IProjectRepository projects,
    IConversationRepository conversations,
    IMeetingRepository meetings,
    ITaskItemRepository taskItems,
    IDeliverableRepository deliverables,
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    TimeProvider time,
    IModelRoleRepository modelRoles,
    IAiServerModelRepository aiServerModels,
    AiAdapterFactory adapters,
    IConfiguration configuration,
    ILogger<ProjectManager> logger) : IProjectManager
{
    public const int MaxDescriptionLength = 2000;
    public const int MaxNoteLength = 4000;
    public const int MaxTags = 10;
    public const int MaxTagLength = 30;
    private const int ConversationsOnPage = 50;

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<List<ProjectSummaryDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var all = await projects.GetAllAsync(userId, cancellationToken);
        return await SummariesAsync(userId, all, cancellationToken);
    }

    public async Task<ProjectWorkspaceDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdAsync(userId, id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        // Projekter fra før step 66 får deres projektbeskrivelse, første gang de hentes, og en slettet fil giver en ny.
        var brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        if (brief is not null && project.BriefFileId != brief.FileId)
        {
            project.BriefFileId = brief.FileId;
        }

        var projectMeetings = await meetings.GetForProjectAsync(userId, id, cancellationToken);
        var tasks = await taskItems.GetForProjectAsync(userId, id, cancellationToken);
        var taskMeetings = tasks.Where(x => x.MeetingId is not null).Select(x => x.MeetingId!.Value).Distinct().ToHashSet();
        var titles = taskMeetings.Count == 0
            ? []
            : (await meetings.GetAllAsync(userId, cancellationToken)).Where(x => taskMeetings.Contains(x.Id)).ToDictionary(x => x.Id, x => x.Title);
        return new ProjectWorkspaceDto
        {
            Summary = (await SummariesAsync(userId, [project], cancellationToken))[0],
            Notes = await projects.GetNotesAsync(userId, id, cancellationToken),
            Conversations = await conversations.GetForProjectAsync(userId, id, ConversationsOnPage, cancellationToken),
            Meetings = projectMeetings,
            Tasks = tasks,
            Deliverables = await deliverables.GetForProjectAsync(userId, id, cancellationToken),
            MeetingTitles = titles,
            Brief = brief
        };
    }

    public async Task<ProjectResultDto> CreateAsync(Guid userId, SaveProjectDto dto, CancellationToken cancellationToken = default)
    {
        var (values, invalid) = Validate(dto);
        if (invalid is not null)
        {
            return invalid;
        }

        if (await projects.NameTakenAsync(userId, values.Name, null, cancellationToken))
        {
            return ProjectResultDto.Fail(ProjectOutcome.NameTaken, "Du har allerede et projekt med det navn.", nameof(SaveProjectDto.Name));
        }

        var folder = await FolderAsync(userId, values.Name, null, cancellationToken);
        if (folder.Error is not null)
        {
            return folder.Error;
        }

        var project = await projects.CreateAsync(userId, new CreateProjectDto
        {
            Name = values.Name,
            Description = values.Description ?? string.Empty,
            Status = values.Status,
            Tags = values.Tags,
            FolderId = folder.Id
        }, cancellationToken);
        project = await WithBriefAsync(userId, project, cancellationToken);
        return new ProjectResultDto { Outcome = ProjectOutcome.Success, Project = (await SummariesAsync(userId, [project], cancellationToken))[0] };
    }

    public async Task<ProjectResultDto> UpdateAsync(Guid userId, Guid id, SaveProjectDto dto, CancellationToken cancellationToken = default)
    {
        var existing = await projects.GetByIdAsync(userId, id, cancellationToken);
        if (existing is null)
        {
            return ProjectResultDto.Fail(ProjectOutcome.NotFound);
        }

        var (values, invalid) = Validate(dto);
        if (invalid is not null)
        {
            return invalid;
        }

        if (await projects.NameTakenAsync(userId, values.Name, id, cancellationToken))
        {
            return ProjectResultDto.Fail(ProjectOutcome.NameTaken, "Du har allerede et projekt med det navn.", nameof(SaveProjectDto.Name));
        }

        var folder = await FolderAsync(userId, values.Name, existing.FolderId, cancellationToken);
        if (folder.Error is not null)
        {
            return folder.Error;
        }

        var project = await projects.UpdateAsync(userId, id, new UpdateProjectDto
        {
            Name = values.Name,
            Description = values.Description ?? string.Empty,
            Status = values.Status,
            Tags = values.Tags,
            FolderId = folder.Id
        }, cancellationToken);
        if (project is null)
        {
            return ProjectResultDto.Fail(ProjectOutcome.NotFound);
        }

        project = await WithBriefAsync(userId, project, cancellationToken);
        return new ProjectResultDto { Outcome = ProjectOutcome.Success, Project = (await SummariesAsync(userId, [project], cancellationToken))[0] };
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdAsync(userId, id, cancellationToken);
        if (project is null)
        {
            return false;
        }

        // Mappen med filerne i papirkurven (som fra siden Dokumenter), så den kan gendannes. Samtaler og møder bliver uden projekt.
        if (project.FolderId is { } folderId && await folders.GetByIdAsync(userId, folderId, cancellationToken) is { IsRoot: false })
        {
            var now = Now;
            var trashed = await folders.TrashAsync(userId, folderId, now, cancellationToken);
            if (trashed.Count > 0)
            {
                await files.TrashInFoldersAsync(userId, trashed, folderId, now, cancellationToken);
            }
        }

        return await projects.DeleteAsync(userId, id, cancellationToken);
    }

    public async Task<ProjectNoteResultDto> AddNoteAsync(Guid userId, Guid projectId, string text, CancellationToken cancellationToken = default)
    {
        if (NoteError(text) is { } error)
        {
            return new ProjectNoteResultDto { Outcome = ProjectOutcome.Invalid, Error = error };
        }

        var note = await projects.AddNoteAsync(userId, projectId, NormalizeNote(text), cancellationToken);
        return new ProjectNoteResultDto { Outcome = note is null ? ProjectOutcome.NotFound : ProjectOutcome.Success, Note = note };
    }

    public async Task<ProjectNoteResultDto> UpdateNoteAsync(Guid userId, Guid noteId, string text, CancellationToken cancellationToken = default)
    {
        if (NoteError(text) is { } error)
        {
            return new ProjectNoteResultDto { Outcome = ProjectOutcome.Invalid, Error = error };
        }

        var note = await projects.UpdateNoteAsync(userId, noteId, NormalizeNote(text), cancellationToken);
        return new ProjectNoteResultDto { Outcome = note is null ? ProjectOutcome.NotFound : ProjectOutcome.Success, Note = note };
    }

    public Task<bool> DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default) =>
        projects.DeleteNoteAsync(userId, noteId, cancellationToken);

    public async Task<ProjectOutcome> LinkAsync(Guid userId, Guid? projectId, Guid? conversationId, Guid? meetingId,
        CancellationToken cancellationToken = default)
    {
        if (conversationId is null == meetingId is null)
        {
            return ProjectOutcome.Invalid;
        }

        if (projectId is { } id && await projects.GetByIdAsync(userId, id, cancellationToken) is null)
        {
            return ProjectOutcome.NotFound;
        }

        var linked = conversationId is { } conversation
            ? await conversations.SetProjectAsync(userId, conversation, projectId, cancellationToken)
            : await meetings.SetProjectAsync(userId, meetingId!.Value, projectId, cancellationToken);
        return linked ? ProjectOutcome.Success : ProjectOutcome.NotFound;
    }

    public async Task<ProjectTaskResultDto> AddTaskAsync(Guid userId, Guid projectId, ProjectTaskDto dto, CancellationToken cancellationToken = default)
    {
        var title = MeetingReportPrompts.Clean(dto.Title);
        var assignee = MeetingReportPrompts.Clean(dto.Assignee);
        var error = title.Length == 0 ? "Skriv opgaven."
            : title.Length > MeetingReportPrompts.MaxItemLength ? $"Opgaven må højst være {MeetingReportPrompts.MaxItemLength} tegn."
            : null;
        if (error is not null || assignee.Length > MeetingReportPrompts.MaxAssigneeLength)
        {
            return new ProjectTaskResultDto
            {
                Outcome = ProjectOutcome.Invalid,
                Error = error ?? $"Den ansvarlige må højst være {MeetingReportPrompts.MaxAssigneeLength} tegn.",
                Field = error is null ? nameof(ProjectTaskDto.Assignee) : nameof(ProjectTaskDto.Title)
            };
        }

        if (await projects.GetByIdAsync(userId, projectId, cancellationToken) is null)
        {
            return new ProjectTaskResultDto { Outcome = ProjectOutcome.NotFound };
        }

        var task = await taskItems.CreateAsync(userId, new CreateTaskItemDto
        {
            ProjectId = projectId,
            Title = title,
            Assignee = assignee.Length == 0 ? null : assignee,
            DueDate = dto.DueDate,
            Origin = MeetingItemOrigin.Decided
        }, cancellationToken);
        return new ProjectTaskResultDto { Outcome = ProjectOutcome.Success, Task = task };
    }

    public async Task<OverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var all = await projects.GetAllAsync(userId, cancellationToken);
        var allMeetings = await meetings.GetAllAsync(userId, cancellationToken);
        var summaries = await SummariesAsync(userId, [.. all.Where(x => x.Status == ProjectStatus.Active)], cancellationToken);
        return new OverviewDto
        {
            Conversations = (await conversations.GetHistoryAsync(userId, 0, 5, includeProjects: true, cancellationToken)).Items,
            Meetings = [.. allMeetings.Take(5)],
            Tasks = await taskItems.GetOpenAsync(userId, 10, cancellationToken),
            Projects = summaries,
            ProjectNames = all.ToDictionary(x => x.Id, x => x.Name),
            MeetingTitles = allMeetings.ToDictionary(x => x.Id, x => x.Title)
        };
    }

    public async Task<List<ProjectSummaryDto>> FindAsync(Guid userId, string? query, int take, CancellationToken cancellationToken = default)
    {
        var words = MeetingReportPrompts.Clean(query).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var matches = (await projects.GetAllAsync(userId, cancellationToken))
            .Where(x => words.Length == 0 || words.All(word => $"{x.Name} {x.Description} {string.Join(' ', x.Tags)}".Contains(word, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(x => x.Status != ProjectStatus.Active)
            .Take(Math.Clamp(take, 1, 20))
            .ToList();
        return await SummariesAsync(userId, matches, cancellationToken);
    }

    public async Task<ProjectDto?> ResolveAsync(Guid userId, string projectIdOrName, CancellationToken cancellationToken = default)
    {
        var text = MeetingReportPrompts.Clean(projectIdOrName);
        if (Guid.TryParse(text, out var id))
        {
            return await projects.GetByIdAsync(userId, id, cancellationToken);
        }

        var all = await projects.GetAllAsync(userId, cancellationToken);
        var exact = all.FirstOrDefault(x => string.Equals(x.Name, text, StringComparison.OrdinalIgnoreCase));
        var partial = all.Where(x => text.Length > 0 && x.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
        return exact ?? (partial.Count == 1 ? partial[0] : null);
    }

    public async Task<ProjectDto?> ProjectOfAsync(Guid userId, Guid? conversationId, Guid? meetingId, CancellationToken cancellationToken = default)
    {
        var projectId = meetingId is { } meeting
            ? (await meetings.GetByIdAsync(userId, meeting, cancellationToken))?.ProjectId
            : conversationId is { } conversation ? (await conversations.GetByIdAsync(userId, conversation, cancellationToken))?.ProjectId : null;
        return projectId is { } id ? await projects.GetByIdAsync(userId, id, cancellationToken) : null;
    }

    /// <summary>Projektet med projektbeskrivelsen, som oprettes, hvis den mangler (step 66).</summary>
    private async Task<ProjectDto> WithBriefAsync(Guid userId, ProjectDto project, CancellationToken cancellationToken)
    {
        var brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        if (brief is not null)
        {
            project.BriefFileId = brief.FileId;
        }

        return project;
    }

    private async Task<List<ProjectSummaryDto>> SummariesAsync(Guid userId, List<ProjectDto> list, CancellationToken cancellationToken)
    {
        if (list.Count == 0)
        {
            return [];
        }

        var conversationCounts = await conversations.CountByProjectAsync(userId, cancellationToken);
        var meetingCounts = await meetings.CountByProjectAsync(userId, cancellationToken);
        var taskCounts = await taskItems.CountOpenByProjectAsync(userId, cancellationToken);
        var paths = await folders.GetPathsAsync(userId, [.. list.Where(x => x.FolderId is not null).Select(x => x.FolderId!.Value)], cancellationToken);
        return [.. list.Select(x => new ProjectSummaryDto
        {
            Project = x,
            FolderPath = x.FolderId is { } folderId && paths.TryGetValue(folderId, out var path) ? path : null,
            ConversationCount = conversationCounts.GetValueOrDefault(x.Id),
            MeetingCount = meetingCounts.GetValueOrDefault(x.Id),
            OpenTaskCount = taskCounts.GetValueOrDefault(x.Id)
        })];
    }

    /// <summary>
    /// Projektets mappe under Projekter. Findes den nuværende mappe (heller ikke i papirkurven), omdøbes den til navnet. Ellers bruges en
    /// mappe med navnet under Projekter, eller der oprettes en. Er navnet taget af en anden mappe, når den nuværende skal omdøbes, er det en fejl.
    /// </summary>
    private async Task<(Guid? Id, ProjectResultDto? Error)> FolderAsync(Guid userId, string name, Guid? currentId, CancellationToken cancellationToken)
    {
        var root = (await folders.EnsureRootsAsync(userId, cancellationToken)).FirstOrDefault(x => x.Root == DocumentRoot.Projects && x.IsRoot);
        if (root is null)
        {
            return (null, null);
        }

        var children = await folders.GetChildrenAsync(userId, root.Id, cancellationToken);
        var sameName = children.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (currentId is { } id && await folders.GetByIdAsync(userId, id, cancellationToken) is { IsRoot: false } current)
        {
            if (current.Name == name)
            {
                return (id, null);
            }

            if (sameName is not null && sameName.Id != id)
            {
                return (null, ProjectResultDto.Fail(ProjectOutcome.NameTaken,
                    $"Der er allerede en mappe med navnet »{name}« under Projekter. Omdøb eller flyt den under Dokumenter først.", nameof(SaveProjectDto.Name)));
            }

            var renamed = await folders.UpdateAsync(userId, id, current.ParentId ?? root.Id, name, cancellationToken);
            return (renamed?.Id ?? id, null);
        }

        return (sameName?.Id ?? (await folders.CreateAsync(userId, root.Id, name, cancellationToken))?.Id, null);
    }

    private static (SaveProjectDto Values, ProjectResultDto? Error) Validate(SaveProjectDto dto)
    {
        var name = MeetingReportPrompts.Clean(dto.Name);
        var description = (dto.Description ?? string.Empty).Replace("\r\n", "\n").Trim();
        var tags = dto.Tags.Select(MeetingReportPrompts.Clean).Where(x => x.Length > 0).DistinctBy(x => x.ToLowerInvariant()).ToList();
        var values = new SaveProjectDto { Name = name, Description = description, Status = dto.Status, Tags = tags };
        if (DocumentNames.Validate(name, isFile: false) is { } nameError)
        {
            return (values, ProjectResultDto.Fail(ProjectOutcome.Invalid, name.Length == 0 ? "Skriv projektets navn." : nameError, nameof(SaveProjectDto.Name)));
        }

        if (description.Length > MaxDescriptionLength)
        {
            return (values, ProjectResultDto.Fail(ProjectOutcome.Invalid, $"Beskrivelsen må højst være {MaxDescriptionLength} tegn.", nameof(SaveProjectDto.Description)));
        }

        if (tags.Count > MaxTags || tags.Any(x => x.Length > MaxTagLength))
        {
            return (values, ProjectResultDto.Fail(ProjectOutcome.Invalid, $"Højst {MaxTags} tags på højst {MaxTagLength} tegn.", nameof(SaveProjectDto.Tags)));
        }

        return Enum.IsDefined(dto.Status)
            ? (values, null)
            : (values, ProjectResultDto.Fail(ProjectOutcome.Invalid, "Vælg en status.", nameof(SaveProjectDto.Status)));
    }

    private static string? NoteError(string? text)
    {
        var note = NormalizeNote(text);
        return note.Length == 0 ? "Skriv noten." : note.Length > MaxNoteLength ? $"Noten må højst være {MaxNoteLength} tegn." : null;
    }

    private static string NormalizeNote(string? text) => (text ?? string.Empty).Replace("\r\n", "\n").Trim();
}
