namespace api.Services.TabbyApi.Dtos.Server;

/// <summary>GET /v1/auth/permission: "admin" for admin-nøglen, "api" for en API-nøgle.</summary>
public class PermissionResponseDto
{
    public string? Permission { get; set; }
}
