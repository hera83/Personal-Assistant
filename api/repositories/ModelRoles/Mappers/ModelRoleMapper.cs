using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ModelRoles.Dtos;

namespace api.Repositories.ModelRoles.Mappers;

public static class ModelRoleMapper
{
    public static readonly Expression<Func<ModelRole, ModelRoleDto>> ToDtoExpression = x => new ModelRoleDto
    {
        Id = x.Id,
        Role = x.Role,
        AiServerModelId = x.AiServerModelId,
        ModelName = x.AiServerModel!.Name,
        AiServerId = x.AiServerModel.AiServerId,
        ContextLength = x.ContextLength,
        KeepAlive = x.KeepAlive,
        UpdatedAt = x.UpdatedAt
    };

    public static ModelRole ToEntity(this SetModelRoleDto dto) => new()
    {
        Role = dto.Role,
        AiServerModelId = dto.AiServerModelId,
        ContextLength = dto.ContextLength,
        KeepAlive = string.IsNullOrWhiteSpace(dto.KeepAlive) ? null : dto.KeepAlive.Trim()
    };

    public static void ApplyTo(this SetModelRoleDto dto, ModelRole entity)
    {
        entity.AiServerModelId = dto.AiServerModelId;
        entity.ContextLength = dto.ContextLength;
        entity.KeepAlive = string.IsNullOrWhiteSpace(dto.KeepAlive) ? null : dto.KeepAlive.Trim();
    }
}
