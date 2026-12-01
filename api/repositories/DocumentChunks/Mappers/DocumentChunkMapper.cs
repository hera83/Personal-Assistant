using System.Linq.Expressions;
using api.Data.Models;
using api.Extensions;
using api.Repositories.DocumentChunks.Dtos;

namespace api.Repositories.DocumentChunks.Mappers;

public static class DocumentChunkMapper
{
    public static readonly Expression<Func<DocumentChunk, DocumentChunkDto>> ToDtoExpression = x => new DocumentChunkDto
    {
        Id = x.Id,
        DocumentFileId = x.DocumentFileId,
        Ordinal = x.Ordinal,
        Heading = x.Heading,
        Content = x.Content
    };

    public static readonly Expression<Func<DocumentChunk, DocumentChunkHitDto>> ToHitDtoExpression = x => new DocumentChunkHitDto
    {
        ChunkId = x.Id,
        FileId = x.DocumentFileId,
        FolderId = x.DocumentFile!.FolderId,
        FileName = x.DocumentFile.Name,
        FileSource = x.DocumentFile.Source,
        Ordinal = x.Ordinal,
        Heading = x.Heading,
        Content = x.Content
    };

    private static readonly Func<DocumentChunk, DocumentChunkDto> CompiledToDto = ToDtoExpression.Compile();

    /// <summary>Teksten, et afsnits embedding beregnes ud fra (step 25): overskrifterne og afsnittet, højst maxChars tegn.</summary>
    public static string EmbeddingText(string? heading, string content, int maxChars) =>
        (string.IsNullOrWhiteSpace(heading) ? content : heading + "\n\n" + content).Truncate(maxChars);

    public static DocumentChunkDto ToDto(this DocumentChunk entity) => CompiledToDto(entity);

    public static DocumentChunk ToEntity(this NewDocumentChunkDto dto, Guid userId, Guid fileId) => new()
    {
        UserId = userId,
        DocumentFileId = fileId,
        Ordinal = dto.Ordinal,
        Heading = dto.Heading is { Length: > 300 } heading ? heading[..300] : dto.Heading,
        Content = dto.Content
    };
}
