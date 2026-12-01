using System.Linq.Expressions;
using web.Data.Models;
using web.Repositories.Users.Dtos;

namespace web.Repositories.Users.Mappers;

public static class UserMapper
{
    public static readonly Expression<Func<User, UserDto>> ToDtoExpression = x => new UserDto
    {
        Id = x.Id,
        UserName = x.UserName,
        DisplayName = x.DisplayName,
        SecurityStamp = x.SecurityStamp,
        IsAdmin = x.IsAdmin,
        IsActive = x.IsActive,
        LastLoginAt = x.LastLoginAt,
        CreatedAt = x.CreatedAt,
        Email = x.Email
    };

    private static readonly Func<User, UserDto> CompiledToDto = ToDtoExpression.Compile();

    public static UserDto ToDto(this User entity) => CompiledToDto(entity);

    public static User ToEntity(this CreateUserDto dto) => new()
    {
        // PasswordHash sættes af repositoriet, som ejer hashingen.
        UserName = dto.UserName.Trim(),
        DisplayName = dto.DisplayName.Trim(),
        IsAdmin = dto.IsAdmin,
        IsActive = true,
        Email = NormalizeEmail(dto.Email)
    };

    public static void ApplyTo(this UpdateUserDto dto, User entity)
    {
        entity.DisplayName = dto.DisplayName.Trim();
        entity.IsAdmin = dto.IsAdmin;
        entity.Email = NormalizeEmail(dto.Email);
        if (entity.IsActive != dto.IsActive)
        {
            entity.IsActive = dto.IsActive;
            entity.SecurityStamp = Guid.NewGuid();
        }
    }

    /// <summary>En tom e-mail gemmes som null, så det unikke indeks kun gælder rigtige adresser.</summary>
    public static string? NormalizeEmail(string? email) => string.IsNullOrWhiteSpace(email) ? null : email.Trim();
}
