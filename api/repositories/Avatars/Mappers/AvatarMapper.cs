using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.Avatars.Dtos;

namespace api.Repositories.Avatars.Mappers;

public static class AvatarMapper
{
    public static readonly Expression<Func<Avatar, AvatarDto>> ToDtoExpression = x => new AvatarDto
    {
        Id = x.Id,
        OriginalFileName = x.OriginalFileName,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<Avatar, AvatarDto> CompiledToDto = ToDtoExpression.Compile();

    public static AvatarDto ToDto(this Avatar entity) => CompiledToDto(entity);

    /// <summary>Metadata for en ny fil. SizeBytes er filens størrelse på disken.</summary>
    public static void ApplyTo(this SaveAvatarDto dto, Avatar entity, string relativePath, long sizeBytes)
    {
        entity.OriginalFileName = Path.GetFileName(dto.OriginalFileName) is { Length: > 0 } name ? name[..Math.Min(name.Length, 255)] : "avatar" + dto.Extension;
        entity.RelativePath = relativePath;
        entity.ContentType = dto.ContentType;
        entity.SizeBytes = sizeBytes;
    }
}
