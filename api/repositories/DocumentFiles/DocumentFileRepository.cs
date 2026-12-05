using System.Text;
using api.Data;
using api.Extensions;
using api.Data.Models;
using api.Repositories.DocumentFiles.Dtos;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFiles.Mappers;
using api.Repositories.DocumentFolders;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.DocumentFiles;

/// <summary>
/// Ejer rækkerne i DocumentFiles og DocumentFileVersions og filerne i app_files/DocumentFiles/ (files.md regel 5). Filer gemmes
/// som &lt;guid&gt;&lt;endelse&gt;, aldrig med brugerens navn. Nyt indhold skrives til en ny fil, og det gamle bliver en version,
/// så en version aldrig ændres. Der gemmes højst <see cref="MaxVersions"/> versioner pr. fil. Afsnittene (DocumentChunks) slettes
/// med filens række (cascade), og triggere fjerner dem fra søgeindekset.
/// </summary>
public class DocumentFileRepository(
    ApiDbContext dbContext,
    IHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<DocumentFileRepository> logger) : IDocumentFileRepository
{
    public const string Folder = "DocumentFiles";
    public const int MaxVersions = 20;

    public Task<DocumentFileDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt == null)
            .Select(DocumentFileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DocumentFileDto?> GetInTrashAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt != null && x.TrashedWithId == null)
            .Select(DocumentFileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<DocumentFileDto>> GetByIdsAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && ids.Contains(x.Id) && x.DeletedAt == null)
            .Select(DocumentFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DocumentFileDto>> GetInFolderAsync(Guid userId, Guid folderId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.FolderId == folderId && x.DeletedAt == null)
            .Select(DocumentFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DocumentFileNameDto>> GetNamesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.DeletedAt == null)
            .Select(DocumentFileMapper.ToNameDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<DocumentFileDto> CreateAsync(Guid userId, CreateDocumentFileDto dto, CancellationToken cancellationToken = default)
    {
        var (relativePath, size) = await WriteAsync(dto.Content, dto.Extension, cancellationToken);
        try
        {
            var entity = dto.ToEntity(userId, relativePath, size, timeProvider.GetUtcNow().UtcDateTime);
            dbContext.DocumentFiles.Add(entity);
            if (dto.ConvertedFrom is not null)
            {
                // Filen er lavet om til Markdown ved upload (step 54). Originalen gemmes ikke, så der er ingen version.
                dbContext.DocumentFileConversions.Add(new DocumentFileConversion
                {
                    UserId = userId,
                    DocumentFileId = entity.Id,
                    ConvertedFrom = DocumentFileMapper.Truncate(dto.ConvertedFrom, 20),
                    Warnings = DocumentFileMapper.JoinWarnings(dto.ConversionWarnings)
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return entity.ToDto();
        }
        catch
        {
            // Der må aldrig ligge en fil uden række (files.md regel 5).
            DeleteFile(relativePath);
            throw;
        }
    }

    public async Task<DocumentFileDto?> UpdateContentAsync(Guid userId, Guid id, UpdateDocumentFileContentDto dto, CancellationToken cancellationToken = default)
    {
        var updated = await ReplaceContentAsync(userId, id, dto, cancellationToken);
        if (updated is not null)
        {
            await PruneVersionsAsync(id, cancellationToken);
        }

        return updated;
    }

    /// <summary>Skriver det nye indhold og gør det nuværende til en version. Gamle versioner ryddes op af kalderen.</summary>
    private async Task<DocumentFileDto?> ReplaceContentAsync(Guid userId, Guid id, UpdateDocumentFileContentDto dto, CancellationToken cancellationToken)
    {
        var entity = await dbContext.DocumentFiles.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt == null, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var (relativePath, size) = await WriteAsync(dto.Content, dto.Extension, cancellationToken);
        try
        {
            dbContext.DocumentFileVersions.Add(entity.ToVersion());
            entity.RelativePath = relativePath;
            entity.ContentType = dto.ContentType;
            entity.SizeBytes = size;
            entity.ContentSource = dto.ContentSource;
            entity.Version++;
            entity.ContentUpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
            entity.IndexState = DocumentIndexState.Pending;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeleteFile(relativePath);
            throw;
        }

        return entity.ToDto();
    }

    public async Task<DocumentFileDto?> UpdateAsync(Guid userId, Guid id, Guid folderId, string name, string contentType, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFiles.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt == null, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        // En ny endelse (fx .txt til .md) giver en ny type, og filen deles op igen.
        if (!string.Equals(entity.ContentType, contentType, StringComparison.OrdinalIgnoreCase))
        {
            entity.ContentType = contentType;
            entity.IndexState = DocumentIndexState.Pending;
        }

        entity.FolderId = folderId;
        entity.Name = name;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<DocumentFileContentDto?> GetContentAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var file = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt == null)
            .Select(x => new { x.RelativePath, x.ContentType, x.Name })
            .FirstOrDefaultAsync(cancellationToken);
        var path = file is null ? null : AbsolutePath(file.RelativePath);
        return path is null || !File.Exists(path) ? null : new DocumentFileContentDto { AbsolutePath = path, ContentType = file!.ContentType, Name = file.Name };
    }

    public async Task<DocumentTextDto?> ReadTextAsync(Guid userId, Guid id, int maxChars, CancellationToken cancellationToken = default)
    {
        var file = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt == null)
            .Select(x => new { x.RelativePath, x.ContentType })
            .FirstOrDefaultAsync(cancellationToken);
        if (file is null)
        {
            return null;
        }

        return DocumentTextExtractor.CanExtract(file.ContentType)
            ? await ExtractTextFileAsync(file.RelativePath, file.ContentType, maxChars, cancellationToken)
            : await ReadTextFileAsync(file.RelativePath, maxChars, cancellationToken);
    }

    public async Task<bool> TrashAsync(Guid userId, Guid id, DateTime deletedAt, CancellationToken cancellationToken = default) =>
        await dbContext.DocumentFiles
            .Where(x => x.UserId == userId && x.Id == id && x.DeletedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(f => f.DeletedAt, deletedAt).SetProperty(f => f.TrashedWithId, (Guid?)null), cancellationToken) > 0;

    public Task<int> TrashInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds, Guid trashedWithId, DateTime deletedAt, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles
            .Where(x => x.UserId == userId && folderIds.Contains(x.FolderId) && x.DeletedAt == null)
            .ExecuteUpdateAsync(x => x.SetProperty(f => f.DeletedAt, deletedAt).SetProperty(f => f.TrashedWithId, trashedWithId), cancellationToken);

    public async Task<DocumentFileDto?> RestoreAsync(Guid userId, Guid id, Guid folderId, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFiles.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id && x.DeletedAt != null && x.TrashedWithId == null, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var taken = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.FolderId == folderId && x.DeletedAt == null)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        entity.FolderId = folderId;
        entity.Name = DocumentPath.UniqueName(entity.Name, taken, isFile: true, label: "gendannet");
        entity.DeletedAt = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<int> RestoreTrashedWithAsync(Guid userId, Guid trashedWithId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles
            .Where(x => x.UserId == userId && x.TrashedWithId == trashedWithId)
            .ExecuteUpdateAsync(x => x.SetProperty(f => f.DeletedAt, (DateTime?)null).SetProperty(f => f.TrashedWithId, (Guid?)null), cancellationToken);

    public Task<List<DocumentFileDto>> GetTrashAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.DeletedAt != null && x.TrashedWithId == null)
            .OrderByDescending(x => x.DeletedAt)
            .Select(DocumentFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<DocumentFileDto>> GetExpiredTrashAsync(DateTime deletedBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.DeletedAt != null && x.DeletedAt < deletedBefore && x.TrashedWithId == null)
            .OrderBy(x => x.DeletedAt)
            .Take(take)
            .Select(DocumentFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<int> PurgeAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        PurgeWhereAsync(userId, dbContext.DocumentFiles.Where(x => x.UserId == userId && ids.Contains(x.Id)), cancellationToken);

    public Task<int> PurgeInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds, CancellationToken cancellationToken = default) =>
        PurgeWhereAsync(userId, dbContext.DocumentFiles.Where(x => x.UserId == userId && folderIds.Contains(x.FolderId)), cancellationToken);

    public async Task<List<DocumentFileVersionDto>?> GetVersionsAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.DocumentFiles.AnyAsync(x => x.UserId == userId && x.Id == fileId && x.DeletedAt == null, cancellationToken))
        {
            return null;
        }

        return await dbContext.DocumentFileVersions.AsNoTracking()
            .Where(x => x.UserId == userId && x.DocumentFileId == fileId)
            .OrderByDescending(x => x.Version)
            .Select(DocumentFileMapper.ToVersionDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<DocumentFileVersionDto?> GetVersionAsync(Guid userId, Guid versionId, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFileVersions.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == versionId && x.DocumentFile!.DeletedAt == null)
            .Select(DocumentFileMapper.ToVersionDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DocumentTextDto?> ReadVersionTextAsync(Guid userId, Guid versionId, int maxChars, CancellationToken cancellationToken = default)
    {
        var version = await dbContext.DocumentFileVersions.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == versionId && x.DocumentFile!.DeletedAt == null)
            .Select(x => new { x.RelativePath, x.ContentType })
            .FirstOrDefaultAsync(cancellationToken);
        if (version is null)
        {
            return null;
        }

        // En original i PDF eller DOCX, der er gemt som version ved migrationen (step 54), vises med den tekst, der kan læses ud af den.
        return DocumentTextExtractor.CanExtract(version.ContentType)
            ? await ExtractTextFileAsync(version.RelativePath, version.ContentType, maxChars, cancellationToken)
            : await ReadTextFileAsync(version.RelativePath, maxChars, cancellationToken);
    }

    public async Task<DocumentFileDto?> RestoreVersionAsync(Guid userId, Guid versionId, DocumentSource contentSource, CancellationToken cancellationToken = default)
    {
        var version = await dbContext.DocumentFileVersions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == versionId && x.DocumentFile!.DeletedAt == null, cancellationToken);
        var source = version is null ? null : AbsolutePath(version.RelativePath);
        if (version is null || !File.Exists(source))
        {
            return null;
        }

        // Versionen kopieres til en ny fil, så versionerne aldrig ændres, og det nuværende indhold bliver selv en version.
        // Gamle versioner ryddes først op, når versionens fil er lukket igen (Windows kan ikke slette en åben fil).
        DocumentFileDto? updated;
        await using (var content = new FileStream(source!, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
        {
            updated = await ReplaceContentAsync(userId, version.DocumentFileId, new UpdateDocumentFileContentDto
            {
                ContentType = version.ContentType,
                Extension = Path.GetExtension(version.RelativePath),
                ContentSource = contentSource,
                Content = content
            }, cancellationToken);
        }

        if (updated is not null)
        {
            await PruneVersionsAsync(updated.Id, cancellationToken);
        }

        return updated;
    }

    public async Task<DocumentFileConversionDto?> GetConversionAsync(Guid userId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var conversion = await dbContext.DocumentFileConversions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId && x.DocumentFileId == fileId, cancellationToken);
        if (conversion is null)
        {
            return null;
        }

        var originalVersionId = conversion.OriginalVersion is { } version
            ? await dbContext.DocumentFileVersions.AsNoTracking()
                .Where(x => x.UserId == userId && x.DocumentFileId == fileId && x.Version == version)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        return conversion.ToConversionDto(originalVersionId);
    }

    public async Task<List<MarkdownMigrationFileDto>> GetMarkdownMigrationCandidatesAsync(int take, CancellationToken cancellationToken = default)
    {
        // Alle filer, der ikke er Markdown, også i papirkurven, undtagen mødelyden (.ogg), og ikke en version, der allerede er fejlet.
        var found = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => !EF.Functions.Like(x.Name, "%.md") && !EF.Functions.Like(x.Name, "%.ogg") && !x.ContentType.StartsWith("audio/"))
            .Where(x => !dbContext.DocumentFileConversions.Any(c => c.DocumentFileId == x.Id && c.FailedVersion == x.Version))
            .OrderBy(x => x.CreatedAt)
            .Take(take)
            .Select(x => new { x.Id, x.UserId, x.FolderId, x.Name, x.ContentType, x.Version, x.DeletedAt, x.RelativePath })
            .ToListAsync(cancellationToken);
        return found.Select(x => new MarkdownMigrationFileDto
        {
            Id = x.Id,
            UserId = x.UserId,
            FolderId = x.FolderId,
            Name = x.Name,
            ContentType = x.ContentType,
            Version = x.Version,
            IsTrashed = x.DeletedAt is not null,
            AbsolutePath = AbsolutePath(x.RelativePath)
        }).ToList();
    }

    public async Task<DocumentFileDto?> ConvertToMarkdownAsync(ConvertDocumentFileDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DocumentFiles.FirstOrDefaultAsync(
            x => x.UserId == dto.UserId && x.Id == dto.Id && x.Version == dto.ExpectedVersion && x.Name == dto.ExpectedName, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        // Navnet må ikke være taget af en anden fil i mappen, heller ikke en i papirkurven, som kan komme tilbage sammen med mappen.
        var taken = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == dto.UserId && x.FolderId == entity.FolderId && x.Id != entity.Id)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);
        var name = DocumentPath.UniqueName(dto.Name, taken.Concat(dto.TakenNames), isFile: true, label: dto.NameLabel);

        var (relativePath, size) = await WriteAsync(dto.Content, DocumentFileHelper.MarkdownExtension, cancellationToken);
        try
        {
            // Originalen bliver en version med sin egen type, så intet går tabt. Den kan ses, men ikke gendannes (DocumentManager).
            var originalVersion = entity.Version;
            dbContext.DocumentFileVersions.Add(entity.ToVersion());
            entity.Name = name;
            entity.RelativePath = relativePath;
            entity.ContentType = DocumentFileHelper.MarkdownContentType;
            entity.SizeBytes = size;
            entity.Version++;
            entity.IndexState = DocumentIndexState.Pending;

            var conversion = await dbContext.DocumentFileConversions.FirstOrDefaultAsync(x => x.DocumentFileId == entity.Id, cancellationToken);
            if (conversion is null)
            {
                conversion = new DocumentFileConversion { UserId = entity.UserId, DocumentFileId = entity.Id };
                dbContext.DocumentFileConversions.Add(conversion);
            }

            conversion.ConvertedFrom = DocumentFileMapper.Truncate(dto.ConvertedFrom, 20);
            conversion.OriginalVersion = originalVersion;
            conversion.Warnings = DocumentFileMapper.JoinWarnings(dto.Warnings);
            conversion.Error = null;
            conversion.FailedVersion = null;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeleteFile(relativePath);
            throw;
        }

        await PruneVersionsAsync(entity.Id, cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> MarkConversionFailedAsync(Guid userId, Guid fileId, int version, string convertedFrom, string error, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.DocumentFiles.AnyAsync(x => x.UserId == userId && x.Id == fileId, cancellationToken))
        {
            return false;
        }

        var conversion = await dbContext.DocumentFileConversions.FirstOrDefaultAsync(x => x.DocumentFileId == fileId, cancellationToken);
        if (conversion is null)
        {
            conversion = new DocumentFileConversion { UserId = userId, DocumentFileId = fileId };
            dbContext.DocumentFileConversions.Add(conversion);
        }

        conversion.ConvertedFrom = DocumentFileMapper.Truncate(convertedFrom, 20);
        conversion.Error = DocumentFileMapper.Truncate(error, DocumentFileMapper.MaxErrorLength);
        conversion.FailedVersion = version;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<PendingIndexFileDto>> GetPendingIndexAsync(int take, CancellationToken cancellationToken = default) =>
        dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.IndexState == DocumentIndexState.Pending && x.DeletedAt == null)
            .OrderBy(x => x.ContentUpdatedAt)
            .Take(take)
            .Select(x => new PendingIndexFileDto { Id = x.Id, UserId = x.UserId, Version = x.Version, Name = x.Name, ContentType = x.ContentType })
            .ToListAsync(cancellationToken);

    public async Task<bool> SetIndexStateAsync(Guid id, int version, DocumentIndexState state, CancellationToken cancellationToken = default) =>
        await dbContext.DocumentFiles
            .Where(x => x.Id == id && x.Version == version)
            .ExecuteUpdateAsync(x => x.SetProperty(f => f.IndexState, state), cancellationToken) > 0;

    public Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        PurgeWhereAsync(userId, dbContext.DocumentFiles.Where(x => x.UserId == userId), cancellationToken);

    /// <summary>Sletter rækkerne (versioner og afsnit følger med via cascade) og derefter filerne på disken.</summary>
    private async Task<int> PurgeWhereAsync(Guid userId, IQueryable<DocumentFile> files, CancellationToken cancellationToken)
    {
        var ids = await files.Select(x => x.Id).ToListAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return 0;
        }

        var paths = await files.Select(x => x.RelativePath).ToListAsync(cancellationToken);
        paths.AddRange(await dbContext.DocumentFileVersions
            .Where(x => x.UserId == userId && ids.Contains(x.DocumentFileId))
            .Select(x => x.RelativePath)
            .ToListAsync(cancellationToken));
        var deleted = await dbContext.DocumentFiles.Where(x => x.UserId == userId && ids.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
        foreach (var path in paths)
        {
            DeleteFile(path);
        }

        return deleted;
    }

    private async Task PruneVersionsAsync(Guid fileId, CancellationToken cancellationToken)
    {
        var old = await dbContext.DocumentFileVersions
            .Where(x => x.DocumentFileId == fileId)
            .OrderByDescending(x => x.Version)
            .Skip(MaxVersions)
            .Select(x => new { x.Id, x.RelativePath })
            .ToListAsync(cancellationToken);
        if (old.Count == 0)
        {
            return;
        }

        var ids = old.Select(x => x.Id).ToList();
        await dbContext.DocumentFileVersions.Where(x => ids.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
        foreach (var version in old)
        {
            DeleteFile(version.RelativePath);
        }
    }

    public DocumentRecordingDto BeginRecording(string extension)
    {
        var relativePath = $"{Folder}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = AbsolutePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new DocumentRecordingDto { RelativePath = relativePath, AbsolutePath = path };
    }

    public async Task<DocumentFileDto?> CompleteRecordingAsync(Guid userId, CompleteDocumentRecordingDto dto, CancellationToken cancellationToken = default)
    {
        var path = IsRecordingPath(dto.RelativePath) ? AbsolutePath(dto.RelativePath) : null;
        if (path is null || !File.Exists(path))
        {
            return null;
        }

        var existing = await dbContext.DocumentFiles.AsNoTracking()
            .Where(x => x.UserId == userId && x.RelativePath == dto.RelativePath)
            .Select(DocumentFileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var entity = new CreateDocumentFileDto
        {
            FolderId = dto.FolderId,
            Name = dto.Name,
            OriginalFileName = dto.Name,
            ContentType = dto.ContentType,
            Source = dto.Source
        }.ToEntity(userId, dto.RelativePath, new FileInfo(path).Length, timeProvider.GetUtcNow().UtcDateTime);
        dbContext.DocumentFiles.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteRecordingAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        if (!IsRecordingPath(relativePath) ||
            await dbContext.DocumentFiles.AnyAsync(x => x.RelativePath == relativePath, cancellationToken) ||
            await dbContext.DocumentFileVersions.AnyAsync(x => x.RelativePath == relativePath, cancellationToken))
        {
            return false;
        }

        DeleteFile(relativePath);
        return true;
    }

    /// <summary>Kun filer direkte i DocumentFiles/ med et GUID som navn, så en sti udefra aldrig rammer andet.</summary>
    private static bool IsRecordingPath(string relativePath)
    {
        var parts = relativePath.Split('/');
        return parts.Length == 2 && parts[0] == Folder && Guid.TryParseExact(Path.GetFileNameWithoutExtension(parts[1]), "N", out _);
    }

    /// <summary>Streamer indholdet til en ny fil (files.md regel 3 og 7) og returnerer den relative sti og størrelsen.</summary>
    private async Task<(string RelativePath, long Size)> WriteAsync(Stream content, string extension, CancellationToken cancellationToken)
    {
        var relativePath = $"{Folder}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var path = AbsolutePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await content.CopyToAsync(file, cancellationToken);
            return (relativePath, file.Length);
        }
        catch
        {
            DeleteFile(relativePath);
            throw;
        }
    }

    private async Task<DocumentTextDto?> ReadTextFileAsync(string relativePath, int maxChars, CancellationToken cancellationToken)
    {
        var path = AbsolutePath(relativePath);
        if (!File.Exists(path))
        {
            return null;
        }

        using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var buffer = new char[Math.Min(maxChars + 1, 1 << 20)];
        var text = new StringBuilder();
        while (text.Length <= maxChars)
        {
            var read = await reader.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, maxChars + 1 - text.Length)), cancellationToken);
            if (read == 0)
            {
                break;
            }

            text.Append(buffer, 0, read);
        }

        var truncated = text.Length > maxChars;
        return new DocumentTextDto { Text = truncated ? text.ToString(0, maxChars) : text.ToString(), Truncated = truncated };
    }

    /// <summary>
    /// Teksten i en PDF eller DOCX (step 25). PdfPig og Open XML SDK læser synkront, så udtrækket kører på en tråd fra puljen. En fil, der
    /// ikke kan læses (ødelagt eller krypteret), giver ingen tekst og Unreadable og logges som en advarsel med stien.
    /// </summary>
    private async Task<DocumentTextDto?> ExtractTextFileAsync(string relativePath, string contentType, int maxChars, CancellationToken cancellationToken)
    {
        var path = AbsolutePath(relativePath);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return await Task.Run(() =>
            {
                using var stream = File.OpenRead(path);
                var (text, truncated) = DocumentTextExtractor.Extract(stream, contentType, maxChars);
                return new DocumentTextDto { Text = text, Truncated = truncated, Extracted = true };
            }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Reading the text in document file {RelativePath} failed", relativePath);
            return new DocumentTextDto { Extracted = true, Unreadable = true };
        }
    }

    private string AbsolutePath(string relativePath) => Path.Combine(environment.ContentRootPath, "app_files", relativePath);

    /// <summary>
    /// Sletter filen på disken. Er den i brug lige nu (fx en download på Windows), bliver den liggende uden række, frem for at
    /// en sletning, der allerede er gemt i databasen, fejler. Det logges som en advarsel med stien, så den kan slettes i hånden.
    /// </summary>
    private void DeleteFile(string relativePath)
    {
        var path = AbsolutePath(relativePath);
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Filen fylder, men kan ikke ses i appen, og den forsvinder ikke af sig selv.
            logger.LogWarning(ex, "Could not delete the document file {RelativePath} in app_files. It has no row and can be deleted by hand", relativePath);
        }
    }
}
