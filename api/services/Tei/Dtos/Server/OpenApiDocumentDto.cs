namespace api.Services.Tei.Dtos.Server;

/// <summary>GET /api-doc/openapi.json (altid åben): titlen "Text Embeddings Inference" genkender TEI, når /info kræver en nøgle.</summary>
public class OpenApiDocumentDto
{
    public OpenApiInfoDto? Info { get; set; }
}
