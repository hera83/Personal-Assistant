namespace api.Services.TabbyApi.Dtos.Server;

/// <summary>GET /.well-known/serviceinfo (altid åben): {"software": {"name": "TabbyAPI", …}, …}.</summary>
public class ServiceInfoResponseDto
{
    public SoftwareDto? Software { get; set; }
}
