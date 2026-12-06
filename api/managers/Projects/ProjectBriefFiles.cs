using System.Text;
using api.Data.Models;
using api.Extensions;
using api.Managers.Projects.Dtos;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.Projects.Dtos;
using api.Repositories.Projects.Interfaces;

namespace api.Managers.Projects;

/// <summary>
/// Projektbeskrivelsens fil (step 66): finder den eller opretter den i projektets mappe, læser teksten og gemmer ny tekst som en ny version.
/// En statisk hjælper med repositories som parametre, så både managers/Projects/ og samtale-manageren kan bruge den uden at kalde hinanden
/// (managers.md regel 6, som DocumentLookup).
/// </summary>
public static class ProjectBriefFiles
{
    /// <summary>Det meste, der læses af projektbeskrivelsen ad gangen. Konteksten og værktøjerne afkorter selv til deres budget.</summary>
    public const int MaxReadChars = 200_000;

    /// <summary>
    /// Projektbeskrivelsen, oprettet, hvis den mangler: filen på projektet, hvis den findes uden for papirkurven i projektets mappe (også en
    /// undermappe), ellers en fil med navnet i mappen, ellers en ny ud fra skabelonen. Null, når projektet ikke har en mappe.
    /// </summary>
    public static async Task<ProjectBriefFileDto?> EnsureAsync(Guid userId, ProjectDto project, IProjectRepository projects,
        IDocumentFolderRepository folders, IDocumentFileRepository files, CancellationToken cancellationToken = default)
    {
        if (project.FolderId is not { } folderId || await folders.GetByIdAsync(userId, folderId, cancellationToken) is not { IsRoot: false })
        {
            return null;
        }

        if (project.BriefFileId is { } briefId && await files.GetByIdAsync(userId, briefId, cancellationToken) is { } existing)
        {
            if (existing.FolderId == folderId || (await folders.GetSubtreeIdsAsync(userId, folderId, cancellationToken)).Contains(existing.FolderId))
            {
                return await ToDtoAsync(userId, existing.Id, existing.FolderId, existing.Name, false, folders, cancellationToken);
            }
        }

        var inFolder = await files.GetInFolderAsync(userId, folderId, cancellationToken);
        var named = inFolder.FirstOrDefault(x => string.Equals(x.Name, ProjectBrief.FileName, StringComparison.OrdinalIgnoreCase));
        var created = named is null;
        if (named is null)
        {
            var taken = inFolder.Select(x => x.Name).Concat((await folders.GetChildrenAsync(userId, folderId, cancellationToken)).Select(x => x.Name));
            var name = DocumentPath.UniqueName(ProjectBrief.FileName, taken, isFile: true);
            await using var content = new MemoryStream(Encoding.UTF8.GetBytes(ProjectBrief.Template(project.Name, project.Description)));
            named = await files.CreateAsync(userId, new CreateDocumentFileDto
            {
                FolderId = folderId,
                Name = name,
                OriginalFileName = name,
                ContentType = DocumentFileHelper.MarkdownContentType,
                Extension = ".md",
                Source = DocumentSource.Assistant,
                Content = content
            }, cancellationToken);
        }

        await projects.SetBriefFileAsync(userId, project.Id, named.Id, cancellationToken);
        return await ToDtoAsync(userId, named.Id, named.FolderId, named.Name, created, folders, cancellationToken);
    }

    /// <summary>Stien og navnet på projektbeskrivelsen uden at oprette den, eller null, når projektet ikke har en (projektsiden og listen).</summary>
    public static async Task<ProjectBriefFileDto?> FindAsync(Guid userId, ProjectDto project, IDocumentFolderRepository folders,
        IDocumentFileRepository files, CancellationToken cancellationToken = default)
    {
        if (project.BriefFileId is not { } briefId || await files.GetByIdAsync(userId, briefId, cancellationToken) is not { } file)
        {
            return null;
        }

        return await ToDtoAsync(userId, file.Id, file.FolderId, file.Name, false, folders, cancellationToken);
    }

    /// <summary>Teksten i projektbeskrivelsen (højst <see cref="MaxReadChars"/> tegn), eller null, når filen ikke kan læses.</summary>
    public static async Task<string?> ReadAsync(Guid userId, Guid fileId, IDocumentFileRepository files, CancellationToken cancellationToken = default) =>
        (await files.ReadTextAsync(userId, fileId, MaxReadChars, cancellationToken)) is { Unreadable: false } text ? text.Text : null;

    /// <summary>Gemmer ny tekst i projektbeskrivelsen. Den gamle tekst bliver en version (DocumentFileVersions), og kilden er assistenten.</summary>
    public static async Task<bool> SaveAsync(Guid userId, Guid fileId, string markdown, IDocumentFileRepository files,
        CancellationToken cancellationToken = default)
    {
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes(markdown));
        return await files.UpdateContentAsync(userId, fileId, new UpdateDocumentFileContentDto
        {
            ContentType = DocumentFileHelper.MarkdownContentType,
            Extension = ".md",
            ContentSource = DocumentSource.Assistant,
            Content = content
        }, cancellationToken) is not null;
    }

    private static async Task<ProjectBriefFileDto> ToDtoAsync(Guid userId, Guid fileId, Guid folderId, string name, bool created,
        IDocumentFolderRepository folders, CancellationToken cancellationToken)
    {
        var paths = await folders.GetPathsAsync(userId, [folderId], cancellationToken);
        return new ProjectBriefFileDto
        {
            FileId = fileId,
            Name = name,
            Path = DocumentPath.Combine(paths.GetValueOrDefault(folderId, string.Empty), name),
            Created = created
        };
    }
}
