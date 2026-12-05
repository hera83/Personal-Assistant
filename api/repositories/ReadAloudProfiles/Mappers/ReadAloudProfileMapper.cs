using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ReadAloudProfiles.Dtos;

namespace api.Repositories.ReadAloudProfiles.Mappers;

public static class ReadAloudProfileMapper
{
    public static readonly Expression<Func<ReadAloudProfile, ReadAloudProfileDto>> ToDtoExpression = x => new ReadAloudProfileDto
    {
        Id = x.Id,
        DocumentFileId = x.DocumentFileId,
        ContentHash = x.ContentHash,
        Data = x.Data,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<ReadAloudProfile, ReadAloudProfileDto> CompiledToDto = ToDtoExpression.Compile();

    public static ReadAloudProfileDto ToDto(this ReadAloudProfile entity) => CompiledToDto(entity);

    public static ReadAloudProfile ToEntity(this SaveReadAloudProfileDto dto, Guid userId, Guid documentFileId) => new()
    {
        UserId = userId,
        DocumentFileId = documentFileId,
        ContentHash = dto.ContentHash,
        Data = dto.Data
    };

    public static void ApplyTo(this SaveReadAloudProfileDto dto, ReadAloudProfile entity)
    {
        entity.ContentHash = dto.ContentHash;
        entity.Data = dto.Data;
    }
}
