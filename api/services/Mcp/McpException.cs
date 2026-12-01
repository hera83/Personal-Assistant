using System.Net;

namespace api.Services.Mcp;

/// <summary>
/// En fejl fra en MCP-server oversat efter services.md regel 15. GlobalExceptionHandler svarer med StatusCode. Må ikke forveksles med
/// SDK'ets ModelContextProtocol.McpException, som servicen oversætter til denne.
/// </summary>
public class McpException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra MCP-serveren, eller null hvis den ikke kunne nås eller svarede med en protokolfejl.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
