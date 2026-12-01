namespace api.Infrastructure.Authentication;

public static class ApiKeyClaimTypes
{
    public const string KeyType = "key_type";
    public const string KeyId = "key_id";

    /// <summary>"true" for nøgler med CanActOnBehalfOfUsers (den betroede klient, step 20), også uden x-user-id.</summary>
    public const string CanActOnBehalfOfUsers = "can_act_on_behalf_of_users";

    /// <summary>Bruger-id'et fra x-user-id (kun fra nøgler, der må handle på vegne af brugere).</summary>
    public const string UserId = "user_id";

    /// <summary>Rollen fra x-user-role, gemt som ClaimTypes.Role.</summary>
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public const string Master = "master";
    public const string Standard = "standard";
}
