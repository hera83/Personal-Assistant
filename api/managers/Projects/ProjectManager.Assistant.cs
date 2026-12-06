using api.Managers.Projects.Dtos;
using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects;

/// <summary>
/// Projekter i assistenten (step 68): opslag ud fra navnet (ProjectNames), åbning i en samtale med det, assistenten arbejder ud fra
/// (ProjectMaterial), oprettelse og åbning i ét, og ændringer i projektbeskrivelsen (ProjectBrief), hvor den gamle tekst bliver en version.
/// Step 69: projektet til et værktøj ud fra navnet eller samtalen (TargetAsync), projektets indhold til Vis projekt (GetContentAsync) og samtalens
/// projekt til oplæsningen (ReadingScopeAsync).
/// </summary>
public partial class ProjectManager
{
    /// <summary>Det længste, der kan skrives i et afsnit af projektbeskrivelsen ad gangen.</summary>
    public const int MaxBriefTextLength = 8000;

    public async Task<ProjectNameResolutionDto> ResolveNameAsync(Guid userId, string name, CancellationToken cancellationToken = default) =>
        ProjectNames.Resolve(await projects.GetAllAsync(userId, cancellationToken), name);

    public async Task<ProjectOpenResultDto> OpenAsync(Guid userId, Guid projectId, Guid? conversationId, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdAsync(userId, projectId, cancellationToken);
        if (project is null)
        {
            return new ProjectOpenResultDto { Outcome = ProjectOutcome.NotFound };
        }

        var linked = false;
        if (conversationId is { } conversation)
        {
            var current = await conversations.GetByIdAsync(userId, conversation, cancellationToken);
            if (current is null)
            {
                return new ProjectOpenResultDto { Outcome = ProjectOutcome.NotFound };
            }

            if (current.ProjectId != projectId)
            {
                linked = await conversations.SetProjectAsync(userId, conversation, projectId, cancellationToken);
            }
        }

        return new ProjectOpenResultDto
        {
            Outcome = ProjectOutcome.Success,
            Linked = linked,
            Material = await ProjectMaterial.LoadAsync(userId, project, projects, folders, files, taskItems, cancellationToken)
        };
    }

    public async Task<ProjectOpenResultDto> CreateAndOpenAsync(Guid userId, Guid? conversationId, string name, string? description,
        CancellationToken cancellationToken = default)
    {
        var created = await CreateAsync(userId, new SaveProjectDto { Name = name, Description = description, Status = Data.Models.ProjectStatus.Active },
            cancellationToken);
        if (created.Outcome != ProjectOutcome.Success || created.Project is null)
        {
            return new ProjectOpenResultDto { Outcome = created.Outcome, Error = created.Error, Field = created.Field };
        }

        return await OpenAsync(userId, created.Project.Project.Id, conversationId, cancellationToken);
    }

    public async Task<ProjectBriefUpdateResultDto> UpdateBriefAsync(Guid userId, Guid projectId, string section, string text, bool replace,
        CancellationToken cancellationToken = default)
    {
        var name = ProjectBrief.SectionName(section);
        if (name is null)
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.Invalid,
                $"Afsnittet findes ikke. Brug et af dem: {string.Join(", ", ProjectBrief.Sections)}.", nameof(section));
        }

        var body = ProjectBrief.Normalize(text);
        if (body.Length == 0 && !replace)
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.Invalid, "Skriv det, der skal stå i afsnittet.", nameof(text));
        }

        if (body.Length > MaxBriefTextLength)
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.Invalid, $"Teksten må højst være {MaxBriefTextLength} tegn ad gangen.", nameof(text));
        }

        var project = await projects.GetByIdAsync(userId, projectId, cancellationToken);
        if (project is null)
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.NotFound);
        }

        var brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        var current = brief is null ? null : await ProjectBriefFiles.ReadAsync(userId, brief.FileId, files, cancellationToken);
        if (brief is null || current is null)
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.NotFound,
                "Projektet har ingen projektbeskrivelse, fordi projektets mappe er slettet. Ret projektet på siden Projekter, så får det en mappe igen.");
        }

        var (markdown, added) = replace ? (ProjectBrief.Replace(current, name, body), 0) : ProjectBrief.Add(current, name, [body]);
        var changed = markdown != current;
        if (changed && !await ProjectBriefFiles.SaveAsync(userId, brief.FileId, markdown, files, cancellationToken))
        {
            return ProjectBriefUpdateResultDto.Fail(ProjectOutcome.NotFound);
        }

        return new ProjectBriefUpdateResultDto
        {
            Outcome = ProjectOutcome.Success,
            Project = project,
            Path = brief.Path,
            Section = name,
            Added = added,
            Replaced = replace && changed,
            Changed = changed,
            SectionText = ProjectBrief.ReadSection(markdown, name)
        };
    }

    /// <summary>Så mange projekter nævnes højst i fejlen, når intet hedder det, modellen gav.</summary>
    private const int MaxProjectsInError = 20;

    public async Task<ProjectTargetDto> TargetAsync(Guid userId, string? project, Guid? conversationId, Guid? meetingId,
        CancellationToken cancellationToken = default)
    {
        var text = project?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return await ProjectOfAsync(userId, conversationId, meetingId, cancellationToken) is { } current
                ? new ProjectTargetDto { Project = current }
                : new ProjectTargetDto
                {
                    Error = meetingId is not null
                        ? "Mødet hører ikke til et projekt. Giv projektets navn, eller knyt mødet til projektet med link_to_project."
                        : "Samtalen hører ikke til et projekt. Giv projektets navn, eller åbn projektet med open_project."
                };
        }

        if (Guid.TryParse(text, out var id))
        {
            return await projects.GetByIdAsync(userId, id, cancellationToken) is { } byId
                ? new ProjectTargetDto { Project = byId }
                : new ProjectTargetDto { Error = "Projektet findes ikke. Find det med find_projects." };
        }

        var all = await projects.GetAllAsync(userId, cancellationToken);
        var found = ProjectNames.Resolve(all, text);
        if (found.Project is { } match)
        {
            return new ProjectTargetDto { Project = match.Project, MatchedFrom = match.Kind == ProjectMatchKind.Sure ? text : null };
        }

        if (found.Suggestions.Count > 0)
        {
            return new ProjectTargetDto
            {
                Error = $"Intet projekt hedder »{text}«. Spørg brugeren: »{ProjectNames.Question(found.Suggestions)}« Kald så funktionen igen med navnet."
            };
        }

        // En del af navnet, når kun ét projekt har den (som ResolveAsync).
        var partial = all.Where(x => x.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
        if (partial.Count == 1)
        {
            return new ProjectTargetDto { Project = partial[0], MatchedFrom = text };
        }

        return new ProjectTargetDto
        {
            Error = all.Count == 0
                ? $"Brugeren har ingen projekter, og intet hedder »{text}«."
                : $"Intet projekt hedder eller ligner »{text}«. Brugerens projekter er: " +
                  $"{string.Join(", ", all.Take(MaxProjectsInError).Select(x => x.Name))}{(all.Count > MaxProjectsInError ? " …" : string.Empty)}."
        };
    }

    public async Task<ProjectContentDto?> GetContentAsync(Guid userId, Guid projectId, int maxFiles, CancellationToken cancellationToken = default)
    {
        var project = await projects.GetByIdAsync(userId, projectId, cancellationToken);
        if (project is null)
        {
            return null;
        }

        var brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        if (brief is not null)
        {
            project.BriefFileId = brief.FileId;
        }

        var tasks = (await taskItems.GetForProjectAsync(userId, projectId, cancellationToken)).Where(ProjectMaterial.IsTask).ToList();
        var taskMeetings = tasks.Where(x => x.MeetingId is not null).Select(x => x.MeetingId!.Value).ToHashSet();
        var projectFiles = await ProjectMaterial.FilesAsync(userId, project, folders, files, maxFiles, cancellationToken);
        return new ProjectContentDto
        {
            Project = project,
            FolderPath = projectFiles.FolderPath,
            Brief = brief,
            Notes = [.. (await projects.GetNotesAsync(userId, projectId, cancellationToken)).OrderByDescending(x => x.CreatedAt)],
            Tasks = tasks,
            Files = projectFiles.Files,
            FileCount = projectFiles.Total,
            Meetings = await meetings.GetForProjectAsync(userId, projectId, cancellationToken),
            Deliverables = await deliverables.GetForProjectAsync(userId, projectId, cancellationToken),
            ConversationCount = (await conversations.CountByProjectAsync(userId, cancellationToken)).GetValueOrDefault(projectId),
            MeetingTitles = taskMeetings.Count == 0
                ? []
                : (await meetings.GetAllAsync(userId, cancellationToken)).Where(x => taskMeetings.Contains(x.Id)).ToDictionary(x => x.Id, x => x.Title)
        };
    }

    public async Task<ProjectReadingScopeDto?> ReadingScopeAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        var project = await ProjectOfAsync(userId, conversationId, null, cancellationToken);
        if (project is null)
        {
            return null;
        }

        var brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        var projectFiles = await ProjectMaterial.FilesAsync(userId, project, folders, files, 0, cancellationToken);
        return new ProjectReadingScopeDto { Project = project, FolderIds = projectFiles.FolderIds, Brief = brief };
    }
}
