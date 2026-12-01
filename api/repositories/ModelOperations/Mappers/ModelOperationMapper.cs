using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ModelOperations.Dtos;

namespace api.Repositories.ModelOperations.Mappers;

public static class ModelOperationMapper
{
    public static readonly Expression<Func<ModelOperation, ModelOperationDto>> ToDtoExpression = x => new ModelOperationDto
    {
        Id = x.Id,
        AiServerId = x.AiServerId,
        Kind = x.Kind,
        ModelName = x.ModelName,
        Status = x.Status,
        StatusText = x.StatusText,
        CompletedBytes = x.CompletedBytes,
        TotalBytes = x.TotalBytes,
        CancelRequested = x.CancelRequested,
        RequestedByUserId = x.RequestedByUserId,
        StartedAt = x.StartedAt,
        FinishedAt = x.FinishedAt,
        Error = x.Error,
        CreatedAt = x.CreatedAt
    };

    private static readonly Func<ModelOperation, ModelOperationDto> CompiledToDto = ToDtoExpression.Compile();

    public static ModelOperationDto ToDto(this ModelOperation entity) => CompiledToDto(entity);

    public static ModelOperation ToEntity(this CreateModelOperationDto dto) => new()
    {
        AiServerId = dto.AiServerId,
        Kind = dto.Kind,
        ModelName = dto.ModelName.Trim(),
        Status = ModelOperationStatus.Queued,
        RequestedByUserId = dto.RequestedByUserId
    };
}
