namespace api.Dtos.Me;

public static class MeMapper
{
    public static GetMeResponseDto ToGetMeResponseDto(Guid userId, bool isAdmin) => new() { UserId = userId, IsAdmin = isAdmin };
}
