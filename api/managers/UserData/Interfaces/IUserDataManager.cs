using api.Managers.UserData.Dtos;

namespace api.Managers.UserData.Interfaces;

public interface IUserDataManager
{
    Task<DeletedUserDataDto> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default);
}
