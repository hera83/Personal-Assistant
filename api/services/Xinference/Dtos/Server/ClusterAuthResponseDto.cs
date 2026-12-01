namespace api.Services.Xinference.Dtos.Server;

/// <summary>GET /v1/cluster/auth (altid åben): om Xinference kræver login eller nøgle. Standard fra v3.0.</summary>
public class ClusterAuthResponseDto
{
    public bool? Auth { get; set; }
}
