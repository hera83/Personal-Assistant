namespace api.Services.KoboldCpp.Dtos.Server;

/// <summary>GET /.well-known/serviceinfo (altid åben): {"software": {"name": "KoboldCpp", "version": "1.125.1", …}, …}.</summary>
public class ServiceInfoResponseDto
{
    public SoftwareDto? Software { get; set; }
}
