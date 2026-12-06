using api.Data;
using api.Data.Models;
using api.Repositories.Projects.Dtos;
using api.Repositories.Projects.Interfaces;
using api.Repositories.Projects.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Projects;

/// <summary>
/// Projekterne (step 18) og deres noter, som kun bruges gennem projektet (repositories.md regel 4). Samtalernes tilknytning ejes af
/// repositories/Conversations/, mødernes af repositories/Meetings/ og opgaverne af repositories/TaskItems/.
/// </summary>
public class ProjectRepository(ApiDbContext dbContext) : IProjectRepository
{
    public async Task<List<ProjectDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var projects = await dbContext.Projects.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(ProjectMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

        // Sorteres her, fordi SQLite's NOCASE kun ser bort fra store og små bogstaver i a-z.
        return [.. projects.OrderBy(x => x.Name, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("da-DK"), ignoreCase: true))];
    }

    public Task<ProjectDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Projects.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(ProjectMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> NameTakenAsync(Guid userId, string name, Guid? exceptId = null, CancellationToken cancellationToken = default)
    {
        var names = await dbContext.Projects.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id != exceptId)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        return names.Any(x => string.Equals(x, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public async Task<ProjectDto> CreateAsync(Guid userId, CreateProjectDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(userId);
        dbContext.Projects.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<ProjectDto?> UpdateAsync(Guid userId, Guid id, UpdateProjectDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Projects.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> SetBriefFileAsync(Guid userId, Guid id, Guid? fileId, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Projects.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        // Filen skal være brugerens egen, så et projekt aldrig peger på en andens fil.
        if (fileId is { } file && !await dbContext.DocumentFiles.AnyAsync(x => x.UserId == userId && x.Id == file, cancellationToken))
        {
            return false;
        }

        entity.BriefFileId = fileId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Projects.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<List<ProjectNoteDto>> GetNotesAsync(Guid userId, Guid projectId, CancellationToken cancellationToken = default) =>
        dbContext.ProjectNotes.AsNoTracking()
            .Where(x => x.ProjectId == projectId && dbContext.Projects.Any(p => p.Id == projectId && p.UserId == userId))
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(ProjectMapper.ToNoteDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<ProjectNoteDto?> AddNoteAsync(Guid userId, Guid projectId, string text, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Projects.AnyAsync(x => x.UserId == userId && x.Id == projectId, cancellationToken))
        {
            return null;
        }

        var note = new ProjectNote { ProjectId = projectId, Text = text };
        dbContext.ProjectNotes.Add(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        return note.ToDto();
    }

    public async Task<ProjectNoteDto?> UpdateNoteAsync(Guid userId, Guid noteId, string text, CancellationToken cancellationToken = default)
    {
        var note = await dbContext.ProjectNotes
            .FirstOrDefaultAsync(x => x.Id == noteId && dbContext.Projects.Any(p => p.Id == x.ProjectId && p.UserId == userId), cancellationToken);
        if (note is null)
        {
            return null;
        }

        note.Text = text;
        await dbContext.SaveChangesAsync(cancellationToken);
        return note.ToDto();
    }

    public async Task<bool> DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default) =>
        await dbContext.ProjectNotes
            .Where(x => x.Id == noteId && dbContext.Projects.Any(p => p.Id == x.ProjectId && p.UserId == userId))
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Projects.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
