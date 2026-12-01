namespace web.Managers.Users.Dtos;

public enum DeleteUserResult
{
    Deleted,
    NotFound,

    /// <summary>api afviste at slette dataene (den indloggede er ikke administrator i api).</summary>
    Forbidden
}
