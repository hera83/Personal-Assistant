using api.Data;
using api.Data.Models;
using api.Repositories.Avatars.Dtos;
using api.Repositories.Avatars.Interfaces;
using api.Repositories.Avatars.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.Avatars;

/// <summary>Ejer både rækken i Avatars og filen i app_files/Avatars/ (files.md regel 5).</summary>
public class AvatarRepository(ApiDbContext dbContext, IHostEnvironment environment) : IAvatarRepository
{
    private const string Folder = "Avatars";

    public Task<AvatarDto?> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Avatars.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(AvatarMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<AvatarFileDto?> GetFileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var avatar = await dbContext.Avatars.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new { x.RelativePath, x.ContentType, x.UpdatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        var path = avatar is null ? null : AbsolutePath(avatar.RelativePath);
        return path is null || !File.Exists(path) ? null : new AvatarFileDto { AbsolutePath = path, ContentType = avatar!.ContentType, UpdatedAt = avatar.UpdatedAt };
    }

    public async Task<AvatarDto> SaveAsync(Guid userId, SaveAvatarDto dto, CancellationToken cancellationToken = default)
    {
        var relativePath = $"{Folder}/{Guid.NewGuid():N}{dto.Extension}";
        var path = AbsolutePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        long size;
        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await dto.Content.CopyToAsync(file, cancellationToken);
            size = file.Length;
        }

        Avatar entity;
        string? oldRelativePath = null;
        try
        {
            entity = await dbContext.Avatars.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken) ?? AddNew(userId);
            if (entity.RelativePath.Length > 0)
            {
                oldRelativePath = entity.RelativePath;
            }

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

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await DeleteAllForUserAsync(userId, cancellationToken) > 0;

    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Avatars.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        if (entities.Count == 0)
        {
            return 0;
        }

        dbContext.Avatars.RemoveRange(entities);
        await dbContext.SaveChangesAsync(cancellationToken);
        foreach (var entity in entities)
        {
            DeleteFile(entity.RelativePath);
        }

        return entities.Count;
    }

    private Avatar AddNew(Guid userId)
    {
        var entity = new Avatar { UserId = userId };
        dbContext.Avatars.Add(entity);
        return entity;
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
