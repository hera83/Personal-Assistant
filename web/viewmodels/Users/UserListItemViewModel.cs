namespace web.ViewModels.Users;

public class UserListItemViewModel
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Den indloggede administrator selv: kan ikke slettes herfra.</summary>
    public bool IsCurrentUser { get; set; }
}
