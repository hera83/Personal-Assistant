namespace api.Services.TabbyApi.Dtos.Server;

/// <summary>GET /v1/status: bl.a. backend med navn og version. TabbyAPI har selv ingen version (løbende udgivelse).</summary>
public class StatusResponseDto
{
    public BackendDto? Backend { get; set; }
}
