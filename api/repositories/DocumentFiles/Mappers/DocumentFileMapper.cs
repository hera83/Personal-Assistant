using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.DocumentFiles.Dtos;

namespace api.Repositories.DocumentFiles.Mappers;

public static class DocumentFileMapper
{
    public static readonly Expression<Func<DocumentFile, DocumentFileDto>> ToDtoExpression = x => new DocumentFileDto
    {
        Id = x.Id,
        UserId = x.UserId,
        FolderId = x.FolderId,
        Name = x.Name,
        OriginalFileName = x.OriginalFileName,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        Source = x.Source,
        ContentSource = x.ContentSource,
        Version = x.Version,
        ContentUpdatedAt = x.ContentUpdatedAt,
        IndexState = x.IndexState,
        DeletedAt = x.DeletedAt,
        TrashedWithId = x.TrashedWithId,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<DocumentFileVersion, DocumentFileVersionDto>> ToVersionDtoExpression = x => new DocumentFileVersionDto
    {
        Id = x.Id,
        DocumentFileId = x.DocumentFileId,
        Version = x.Version,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        ContentSource = x.ContentSource,
        ContentUpdatedAt = x.ContentUpdatedAt
    };

    private static readonly Func<DocumentFile, DocumentFileDto> CompiledToDto = ToDtoExpression.Compile();

    public static DocumentFileDto ToDto(this DocumentFile entity) => CompiledToDto(entity);

    public static DocumentFile ToEntity(this CreateDocumentFileDto dto, Guid userId, string relativePath, long sizeBytes, DateTime now) => new()
    {
        UserId = userId,
        FolderId = dto.FolderId,
        Name = dto.Name,
        OriginalFileName = dto.OriginalFileName.Length > 200 ? dto.OriginalFileName[..200] : dto.OriginalFileName,
        RelativePath = relativePath,
        ContentType = dto.ContentType,
        SizeBytes = sizeBytes,
        Source = dto.Source,
        ContentSource = dto.Source,
        Version = 1,
        ContentUpdatedAt = now,
        IndexState = DocumentIndexState.Pending
    };

    /// <summary>Det nuværende indhold som en version, før filen får nyt indhold.</summary>
    public static DocumentFileVersion ToVersion(this DocumentFile entity) => new()
    {
        UserId = entity.UserId,
        DocumentFileId = entity.Id,
        Version = entity.Version,
        RelativePath = entity.RelativePath,
        ContentType = entity.ContentType,
        SizeBytes = entity.SizeBytes,
        ContentSource = entity.ContentSource,
        ContentUpdatedAt = entity.ContentUpdatedAt
    };
}
