using api.Data;
using api.Data.Models;
using api.Repositories.DocumentFolders.Dtos;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.DocumentFolders.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DocumentFolders;

/// <summary>
/// Mapperne i brugernes dokumenter. Stier slås op i hukommelsen ud fra alle brugerens mapper, fordi en bruger har få mapper.
/// Papirkurven: en slettet mappe får DeletedAt, og dens undermapper får også TrashedWithId (den mappe, der blev slettet).
/// Filerne i mapperne håndteres af DocumentManager via IDocumentFileRepository.
/// </summary>
public class DocumentFolderRepository(ApiDbContext dbContext) : IDocumentFolderRepository
{
    public async Task<List<DocumentFolderDto>> EnsureRootsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roots = await dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.ParentId == null)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        var missing = DocumentRoots.All.Where(root => roots.All(x => x.Root != root)).ToList();
        if (missing.Count > 0)
        {
            var added = missing.Select(root => new DocumentFolder { UserId = userId, Root = root, Name = DocumentRoots.Name(root) }).ToList();
            dbContext.DocumentFolders.AddRange(added);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                roots.AddRange(added.Select(x => x.ToDto()));
            }
            catch (DbUpdateException)
            {
                // En anden forespørgsel oprettede rødderne samtidig (det unikke indeks på UserId og Root).
                foreach (var entity in added)
                {
                    dbContext.Entry(entity).State = EntityState.Detached;
                }

                roots = await dbContext.DocumentFolders.AsNoTracking()
                    .Where(x => x.UserId == userId && x.ParentId == null)
                    .Select(DocumentFolderMapper.ToDtoExpression)
                    .ToListAsync(cancellationToken);
            }
        }

        return DocumentRoots.All.Select(root => roots.First(x => x.Root == root)).ToList();
    }

    public Task<DocumentFolderDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt == null)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DocumentFolderDto?> GetInTrashAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt != null && x.TrashedWithId == null)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<DocumentFolderDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.DeletedAt == null)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DocumentFolderDto>> GetChildrenAsync(Guid userId, Guid parentId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.ParentId == parentId && x.DeletedAt == null)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<DocumentFolderDto?> ResolvePathAsync(Guid userId, string path, CancellationToken cancellationToken = default)
    {
        var names = DocumentPath.Split(path);
        if (names.Count == 0 || !DocumentRoots.TryParse(names[0], out var root))
        {
            return null;
        }

        var roots = await EnsureRootsAsync(userId, cancellationToken);
        var folders = await GetAllAsync(userId, cancellationToken);
        var current = roots.First(x => x.Root == root);
        foreach (var name in names.Skip(1))
        {
            current = folders.FirstOrDefault(x => x.ParentId == current.Id && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (current is null)
            {
                return null;
            }
        }

        return current;
    }

    public async Task<Dictionary<Guid, string>> GetPathsAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        // Også mapper i papirkurven, så en slettet fil kan vise, hvor den lå.
        var folders = await dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new { x.Id, x.ParentId, x.Name })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var paths = new Dictionary<Guid, string>();
        foreach (var id in ids.Distinct())
        {
            var names = new List<string>();
            for (var current = folders.GetValueOrDefault(id); current is not null && names.Count < 100; current = current.ParentId is { } parent ? folders.GetValueOrDefault(parent) : null)
            {
                names.Insert(0, current.Name);
            }

            if (names.Count > 0)
            {
                paths[id] = DocumentPath.Combine(names);
            }
        }

        return paths;
    }

    public async Task<DocumentFolderDto?> CreateAsync(Guid userId, Guid parentId, string name, CancellationToken cancellationToken = default)
    {
        var parent = await GetByIdAsync(userId, parentId, cancellationToken);
        if (parent is null)
        {
            return null;
        }

        var entity = DocumentFolderMapper.ToEntity(userId, parent, name);
        dbContext.DocumentFolders.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<DocumentFolderDto?> UpdateAsync(Guid userId, Guid id, Guid parentId, string name, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFolders.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt == null && x.ParentId != null, cancellationToken);
        var parent = await GetByIdAsync(userId, parentId, cancellationToken);
        if (entity is null || parent is null)
        {
            return null;
        }

        // Flyttes mappen til en anden rod, skifter hele undertræet rod.
        if (parent.Root != entity.Root)
        {
            var subtree = await GetSubtreeIdsAsync(userId, id, cancellationToken);
            await foreach (var folder in dbContext.DocumentFolders.Where(x => x.UserId == userId && subtree.Contains(x.Id)).AsAsyncEnumerable().WithCancellation(cancellationToken))
            {
                folder.Root = parent.Root;
            }
        }

        entity.ParentId = parent.Id;
        entity.Name = name;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<List<Guid>> GetSubtreeIdsAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var children = (await dbContext.DocumentFolders.AsNoTracking()
                .Where(x => x.UserId == userId && x.ParentId != null)
                .Select(x => new { x.Id, ParentId = x.ParentId!.Value })
                .ToListAsync(cancellationToken))
            .ToLookup(x => x.ParentId, x => x.Id);
        var result = new List<Guid> { id };
        for (var i = 0; i < result.Count; i++)
        {
            result.AddRange(children[result[i]]);
        }

        return result;
    }

    public async Task<List<Guid>> TrashAsync(Guid userId, Guid id, DateTime deletedAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFolders.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt == null && x.ParentId != null, cancellationToken);
        if (entity is null)
        {
            return [];
        }

        // Mapper, der allerede lå i papirkurven, beholder deres egen plads der.
        var subtree = await GetSubtreeIdsAsync(userId, id, cancellationToken);
        var descendants = await dbContext.DocumentFolders
            .Where(x => x.UserId == userId && subtree.Contains(x.Id) && x.Id != id && x.DeletedAt == null)
            .ToListAsync(cancellationToken);
        entity.DeletedAt = deletedAt;
        entity.TrashedWithId = null;
        foreach (var folder in descendants)
        {
            folder.DeletedAt = deletedAt;
            folder.TrashedWithId = id;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return [id, .. descendants.Select(x => x.Id)];
    }

    public async Task<DocumentFolderDto?> RestoreAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFolders.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt != null && x.TrashedWithId == null, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        // Findes den oprindelige overmappe ikke længere, gendannes mappen i sin rod. Er navnet taget, får den et nyt.
        var parent = entity.ParentId is { } parentId ? await GetByIdAsync(userId, parentId, cancellationToken) : null;
        parent ??= (await EnsureRootsAsync(userId, cancellationToken)).First(x => x.Root == entity.Root);
        var taken = await dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.ParentId == parent.Id && x.DeletedAt == null)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        entity.ParentId = parent.Id;
        entity.Name = DocumentPath.UniqueName(entity.Name, taken, isFile: false, label: "gendannet");
        entity.DeletedAt = null;
        var descendants = await dbContext.DocumentFolders.Where(x => x.UserId == userId && x.TrashedWithId == id).ToListAsync(cancellationToken);
        foreach (var folder in descendants)
        {
            folder.DeletedAt = null;
            folder.TrashedWithId = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<List<DocumentFolderDto>> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.UserId == userId && x.DeletedAt != null && x.TrashedWithId == null)
            .OrderByDescending(x => x.DeletedAt)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DocumentFolderDto>> GetExpiredTrashAsync(DateTime deletedBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.AsNoTracking()
            .Where(x => x.DeletedAt != null && x.DeletedAt < deletedBefore && x.TrashedWithId == null)
            .OrderBy(x => x.DeletedAt)
            .Take(take)
            .Select(DocumentFolderMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<int> PurgeAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var subtree = await GetSubtreeIdsAsync(userId, id, cancellationToken);
        return await dbContext.DocumentFolders
            .Where(x => x.UserId == userId && subtree.Contains(x.Id) && x.ParentId != null)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFolders.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
