using api.Managers.Projects.Dtos;
using api.Repositories.Projects.Dtos;

namespace api.Managers.Projects;

/// <summary>
/// Projekter i assistenten (step 68): opslag ud fra navnet (ProjectNames), åbning i en samtale med det, assistenten arbejder ud fra
/// (ProjectMaterial), oprettelse og åbning i ét, og ændringer i projektbeskrivelsen (ProjectBrief), hvor den gamle tekst bliver en version.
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
}
