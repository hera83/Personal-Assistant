using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.PasswordResetTokens.Dtos;

namespace web.Repositories.PasswordResetTokens.Mappers;

public static class PasswordResetTokenMapper
{
    public static readonly Expression<Func<PasswordResetToken, PasswordResetTokenDto>> ToDtoExpression = x => new PasswordResetTokenDto
    {
        Id = x.Id,
        UserId = x.UserId,
        ExpiresAt = x.ExpiresAt
    };

    private static readonly Func<PasswordResetToken, PasswordResetTokenDto> CompiledToDto = ToDtoExpression.Compile();

    public static PasswordResetTokenDto ToDto(this PasswordResetToken entity) => CompiledToDto(entity);

    public static PasswordResetToken ToEntity(this CreatePasswordResetTokenDto dto) => new()
    {
        UserId = dto.UserId,
        TokenHash = dto.TokenHash,
        ExpiresAt = dto.ExpiresAt
    };
}
