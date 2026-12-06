using api.Data.Models;
using api.Managers.Projects.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Projects.Dtos;
using api.Repositories.Projects.Interfaces;
using api.Repositories.TaskItems.Interfaces;

namespace api.Managers.Projects;

/// <summary>
/// Henter det, assistenten arbejder ud fra i et projekt (step 68): projektbeskrivelsen (oprettet, hvis den mangler, ProjectBriefFiles), de åbne
/// opgaver (projektets egne og dem fra projektets møder, ikke forslag, der ikke er bekræftet), noterne og filerne i projektets mappe med undermapper.
/// Statisk hjælper, så både projekterne (Åbn projekt og Vis projekt) og samtalen (konteksten) kan bruge den (managers.md regel 6).
/// </summary>
public static class ProjectMaterial
{
    /// <summary>Så mange filer hentes højst (de nyeste).</summary>
    public const int MaxFiles = 50;

    public static async Task<ProjectMaterialDto> LoadAsync(Guid userId, ProjectDto project, IProjectRepository projects, IDocumentFolderRepository folders,
        IDocumentFileRepository files, ITaskItemRepository taskItems, CancellationToken cancellationToken = default)
    {
        var material = new ProjectMaterialDto { Project = project };
        material.Brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        if (material.Brief is not null)
        {
            project.BriefFileId = material.Brief.FileId;
            material.BriefText = await ProjectBriefFiles.ReadAsync(userId, material.Brief.FileId, files, cancellationToken);
        }

        material.OpenTasks = [.. (await taskItems.GetForProjectAsync(userId, project.Id, cancellationToken))
            .Where(x => !x.IsDone && IsTask(x))
            .OrderBy(x => x.DueDate is null)
            .ThenBy(x => x.DueDate)
            .ThenBy(x => x.CreatedAt)];
        material.Notes = [.. (await projects.GetNotesAsync(userId, project.Id, cancellationToken)).OrderByDescending(x => x.CreatedAt)];

        var projectFiles = await FilesAsync(userId, project, folders, files, MaxFiles, cancellationToken);
        material.FolderIds = projectFiles.FolderIds;
        material.FolderPath = projectFiles.FolderPath;
        material.Files = projectFiles.Files;
        return material;
    }

    /// <summary>En opgave, der hører til projektet: ikke et forslag under et møde, som brugeren ikke har bekræftet (step 17).</summary>
    public static bool IsTask(Repositories.TaskItems.Dtos.TaskItemDto task) => task.LiveStatus is null or LiveSuggestionStatus.Confirmed;

    /// <summary>
    /// Filerne i projektets mappe med undermapper, de nyeste først (højst take), og mappens sti (step 69: også Vis projekt). Tom, når projektets
    /// mappe er slettet eller er en rod.
    /// </summary>
    public static async Task<ProjectFilesDto> FilesAsync(Guid userId, ProjectDto project, IDocumentFolderRepository folders, IDocumentFileRepository files,
        int take = MaxFiles, CancellationToken cancellationToken = default)
    {
        var result = new ProjectFilesDto();
        if (project.FolderId is not { } folderId || await folders.GetByIdAsync(userId, folderId, cancellationToken) is not { IsRoot: false })
        {
            return result;
        }

        result.FolderIds = await folders.GetSubtreeIdsAsync(userId, folderId, cancellationToken);
        var inProject = result.FolderIds.ToHashSet();
        var all = (await files.GetNamesAsync(userId, cancellationToken)).Where(x => inProject.Contains(x.FolderId)).ToList();
        var names = all.OrderByDescending(x => x.ContentUpdatedAt).Take(Math.Max(0, take)).ToList();
        var paths = await folders.GetPathsAsync(userId, [.. names.Select(x => x.FolderId).Append(folderId).Distinct()], cancellationToken);
        result.Total = all.Count;
        result.FolderPath = paths.GetValueOrDefault(folderId);
        result.Files = [.. names.Select(x => new ProjectFileDto
        {
            Id = x.Id,
            Name = x.Name,
            Path = paths.TryGetValue(x.FolderId, out var path) ? $"{path}/{x.Name}" : x.Name,
            ContentUpdatedAt = x.ContentUpdatedAt
        })];
        return result;
    }
}
