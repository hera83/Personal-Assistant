using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.DocumentFolders.Dtos;

namespace api.Repositories.DocumentFolders.Mappers;

public static class DocumentFolderMapper
{
    public static readonly Expression<Func<DocumentFolder, DocumentFolderDto>> ToDtoExpression = x => new DocumentFolderDto
    {
        Id = x.Id,
        UserId = x.UserId,
        ParentId = x.ParentId,
        Root = x.Root,
        Name = x.Name,
        DeletedAt = x.DeletedAt,
        TrashedWithId = x.TrashedWithId,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<DocumentFolder, DocumentFolderDto> CompiledToDto = ToDtoExpression.Compile();

    public static DocumentFolderDto ToDto(this DocumentFolder entity) => CompiledToDto(entity);

    /// <summary>En ny mappe i en anden mappe. Roden følger overmappen.</summary>
    public static DocumentFolder ToEntity(Guid userId, DocumentFolderDto parent, string name) => new()
    {
        UserId = userId,
        ParentId = parent.Id,
        Root = parent.Root,
        Name = name
    };
}
