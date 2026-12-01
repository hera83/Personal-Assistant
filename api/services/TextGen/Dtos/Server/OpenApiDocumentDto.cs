using System.Text.Json;

namespace api.Services.TextGen.Dtos.Server;

/// <summary>GET /openapi.json (FastAPI, altid åben). Kun stierne bruges, til Find automatisk, når TextGen kræver en nøgle.</summary>
public class OpenApiDocumentDto
{
    public Dictionary<string, JsonElement> Paths { get; set; } = [];
}
