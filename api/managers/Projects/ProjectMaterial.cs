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
/// Statisk hjælper, så både projekterne (Åbn projekt) og samtalen (konteksten) kan bruge den (managers.md regel 6).
/// </summary>
public static class ProjectMaterial
{
    /// <summary>Så mange filer hentes højst (de nyeste).</summary>
    public const int MaxFiles = 50;

    public static async Task<ProjectMaterialDto> LoadAsync(Guid userId, ProjectDto project, IProjectRepository projects, IDocumentFolderRepository folders,
        IDocumentFileRepository files, ITaskItemRepository taskItems, CancellationToken cancellationToken = default)
    {
        var material = new ProjectMaterialDto { Project = project };
        if (project.FolderId is { } folderId && await folders.GetByIdAsync(userId, folderId, cancellationToken) is { IsRoot: false })
        {
            material.FolderIds = await folders.GetSubtreeIdsAsync(userId, folderId, cancellationToken);
        }

        material.Brief = await ProjectBriefFiles.EnsureAsync(userId, project, projects, folders, files, cancellationToken);
        if (material.Brief is not null)
        {
            project.BriefFileId = material.Brief.FileId;
            material.BriefText = await ProjectBriefFiles.ReadAsync(userId, material.Brief.FileId, files, cancellationToken);
        }

        material.OpenTasks = [.. (await taskItems.GetForProjectAsync(userId, project.Id, cancellationToken))
            .Where(x => !x.IsDone && x.LiveStatus is null or LiveSuggestionStatus.Confirmed)
            .OrderBy(x => x.DueDate is null)
            .ThenBy(x => x.DueDate)
            .ThenBy(x => x.CreatedAt)];
        material.Notes = [.. (await projects.GetNotesAsync(userId, project.Id, cancellationToken)).OrderByDescending(x => x.CreatedAt)];

        if (material.FolderIds.Count > 0)
        {
            var inProject = material.FolderIds.ToHashSet();
            var names = (await files.GetNamesAsync(userId, cancellationToken))
                .Where(x => inProject.Contains(x.FolderId))
                .OrderByDescending(x => x.ContentUpdatedAt)
                .Take(MaxFiles)
                .ToList();
            var paths = await folders.GetPathsAsync(userId, [.. names.Select(x => x.FolderId).Distinct()], cancellationToken);
            material.FolderPath = (await folders.GetPathsAsync(userId, [project.FolderId!.Value], cancellationToken)).GetValueOrDefault(project.FolderId!.Value);
            material.Files = [.. names.Select(x => new ProjectFileDto
            {
                Id = x.Id,
                Name = x.Name,
                Path = paths.TryGetValue(x.FolderId, out var path) ? $"{path}/{x.Name}" : x.Name,
                ContentUpdatedAt = x.ContentUpdatedAt
            })];
        }

        return material;
    }
}
