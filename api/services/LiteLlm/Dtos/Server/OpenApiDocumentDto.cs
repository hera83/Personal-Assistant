namespace api.Services.LiteLlm.Dtos.Server;

/// <summary>GET /openapi.json (åben): info.title er "LiteLLM API", og info.version er LiteLLM's version. Kun info bruges.</summary>
public class OpenApiDocumentDto
{
    public OpenApiInfoDto? Info { get; set; }
}
