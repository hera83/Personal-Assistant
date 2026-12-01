namespace web.Managers.Users.Dtos;

/// <summary>Udfaldet af at nulstille en adgangskode med et link fra Glemt adgangskode? (managers.md regel 5).</summary>
public enum ResetPasswordResult
{
    Success,

    /// <summary>Linket er brugt, udløbet eller findes ikke, eller brugeren er deaktiveret.</summary>
    InvalidToken
}
