using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.WorkFiles.Dtos;

namespace api.Repositories.WorkFiles.Mappers;

public static class WorkFileMapper
{
    public static readonly Expression<Func<WorkFile, WorkFileDto>> ToDtoExpression = x => new WorkFileDto
    {
        Id = x.Id,
        Name = x.Name,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<WorkFile, WorkFileDto> CompiledToDto = ToDtoExpression.Compile();

    public static WorkFileDto ToDto(this WorkFile entity) => CompiledToDto(entity);

    /// <summary>Metadata for en ny fil (ikke navnet, som beholder sin stavemåde fra første gang). SizeBytes er filens størrelse på disken.</summary>
    public static void ApplyTo(this SaveWorkFileDto dto, WorkFile entity, string relativePath, long sizeBytes)
    {
        entity.RelativePath = relativePath;
        entity.ContentType = dto.ContentType;
        entity.SizeBytes = sizeBytes;
    }
}
