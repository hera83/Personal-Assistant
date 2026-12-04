using api.Data;
using api.Data.Models;
using api.Repositories.WorkFiles.Dtos;
using api.Repositories.WorkFiles.Interfaces;
using api.Repositories.WorkFiles.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.WorkFiles;

/// <summary>Ejer både rækkerne i WorkFiles og filerne i app_files/Workspace/ (files.md regel 5).</summary>
public class WorkFileRepository(ApiDbContext dbContext, IHostEnvironment environment) : IWorkFileRepository
{
    private const string Folder = "Workspace";

    public Task<List<WorkFileDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.WorkFiles.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Name)
            .Select(WorkFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<WorkFileDto?> GetByNameAsync(Guid userId, string name, CancellationToken cancellationToken = default) =>
        dbContext.WorkFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Name == name)
            .Select(WorkFileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<WorkFileUsageDto> GetUsageAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var sizes = await dbContext.WorkFiles.AsNoTracking().Where(x => x.UserId == userId).Select(x => x.SizeBytes).ToListAsync(cancellationToken);
        return new WorkFileUsageDto { Count = sizes.Count, TotalBytes = sizes.Sum() };
    }

    public async Task<string?> ReadTextAsync(Guid userId, string name, CancellationToken cancellationToken = default)
    {
        var relativePath = await dbContext.WorkFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Name == name)
            .Select(x => x.RelativePath)
            .FirstOrDefaultAsync(cancellationToken);
        var path = relativePath is null ? null : AbsolutePath(relativePath);
        return path is null || !File.Exists(path) ? null : await File.ReadAllTextAsync(path, cancellationToken);
    }

    public async Task<WorkFileDto> SaveAsync(Guid userId, SaveWorkFileDto dto, CancellationToken cancellationToken = default)
    {
        var relativePath = $"{Folder}/{Guid.NewGuid():N}{ExtensionOf(dto.Name)}";
        var path = AbsolutePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        long size;
        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await dto.Content.CopyToAsync(file, cancellationToken);
            size = file.Length;
        }

        WorkFile entity;
        string? oldRelativePath = null;
        try
        {
            var existing = await dbContext.WorkFiles.FirstOrDefaultAsync(x => x.UserId == userId && x.Name == dto.Name, cancellationToken);
            if (existing is null)
            {
                entity = new WorkFile { UserId = userId, Name = dto.Name };
                dbContext.WorkFiles.Add(entity);
            }
            else
            {
                entity = existing;
                oldRelativePath = entity.RelativePath;
            }

            // Navnet beholder sin stavemåde fra første gang. Stien er altid ny, så rækken altid er rettet, og UpdatedAt flyttes.
            dto.ApplyTo(entity, relativePath, size);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Der må aldrig ligge en fil uden række (files.md regel 5).
            File.Delete(path);
            throw;
        }

        if (oldRelativePath is not null)
        {
            DeleteFile(oldRelativePath);
        }

        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid userId, string name, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.WorkFiles.FirstOrDefaultAsync(x => x.UserId == userId && x.Name == name, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dbContext.WorkFiles.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        DeleteFile(entity.RelativePath);
        return true;
    }

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await DeleteAsync(await dbContext.WorkFiles.Where(x => x.UserId == userId).ToListAsync(cancellationToken), cancellationToken);

    public async Task<int> DeleteNotChangedSinceAsync(DateTime beforeUtc, CancellationToken cancellationToken = default) =>
        await DeleteAsync(await dbContext.WorkFiles.Where(x => x.UpdatedAt < beforeUtc).ToListAsync(cancellationToken), cancellationToken);

    /// <summary>Sletter rækkerne og så filerne, så der aldrig ligger en række uden fil.</summary>
    private async Task<int> DeleteAsync(List<WorkFile> entities, CancellationToken cancellationToken)
    {
        if (entities.Count == 0)
        {
            return 0;
        }

        dbContext.WorkFiles.RemoveRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);
        foreach (var entity in entities)
        {
            DeleteFile(entity.RelativePath);
        }

        return entities.Count;
    }

    /// <summary>Endelsen med små bogstaver, kun bogstaver og tal (højst 10 tegn), ellers ingen. Navnet bruges aldrig som sti.</summary>
    private static string ExtensionOf(string name)
    {
        var extension = Path.GetExtension(name).ToLowerInvariant();
        return extension.Length is > 1 and <= 10 && extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension : string.Empty;
    }

    private string AbsolutePath(string relativePath) => Path.Combine(environment.ContentRootPath, "app_files", relativePath);

    private void DeleteFile(string relativePath)
    {
        var path = AbsolutePath(relativePath);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
