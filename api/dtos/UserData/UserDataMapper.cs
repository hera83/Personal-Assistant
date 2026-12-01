using api.Managers.UserData.Dtos;

namespace api.Dtos.UserData;

public static class UserDataMapper
{
    public static DeleteUserDataResponseDto ToDeleteUserDataResponseDto(this DeletedUserDataDto dto) => new()
    {
        UserId = dto.UserId,
        Deleted = new Dictionary<string, int>(dto.Deleted)
    };
}
