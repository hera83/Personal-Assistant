using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ToolPermissions.Dtos;

namespace api.Repositories.ToolPermissions.Mappers;

public static class ToolPermissionMapper
{
    public static readonly Expression<Func<ToolPermission, ToolPermissionDto>> ToDtoExpression = x => new ToolPermissionDto
    {
        ToolName = x.ToolName,
        Mode = x.Mode
    };

    private static readonly Func<ToolPermission, ToolPermissionDto> CompiledToDto = ToDtoExpression.Compile();

    public static ToolPermissionDto ToDto(this ToolPermission entity) => CompiledToDto(entity);

    public static ToolPermission ToEntity(this SetToolPermissionDto dto, Guid? userId, ToolPermissionMode mode) => new()
    {
        UserId = userId,
        ToolName = dto.ToolName,
        Mode = mode
    };

    public static void ApplyTo(this SetToolPermissionDto dto, ToolPermission entity, ToolPermissionMode mode) => entity.Mode = mode;
}
