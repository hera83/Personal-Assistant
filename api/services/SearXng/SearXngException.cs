using System.Net;

namespace api.Services.SearXng;

/// <summary>En fejl fra SearXNG oversat efter services.md regel 15. GlobalExceptionHandler svarer med StatusCode.</summary>
public class SearXngException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra SearXNG, eller null hvis den ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
