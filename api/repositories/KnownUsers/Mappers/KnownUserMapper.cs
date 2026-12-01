using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.KnownUsers.Dtos;

namespace api.Repositories.KnownUsers.Mappers;

public static class KnownUserMapper
{
    public static readonly Expression<Func<KnownUser, KnownUserDto>> ToDtoExpression = x => new KnownUserDto
    {
        UserId = x.UserId,
        IsAdmin = x.IsAdmin,
        LastSeenAt = x.LastSeenAt
    };
}
