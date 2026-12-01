using System.Net;

namespace api.Infrastructure.AiAdapters;

/// <summary>
/// Fælles basis for adapternes exceptions (aiservers.md regel 6). GlobalExceptionHandler har én case for alle.
/// </summary>
public class AiServerException(
    HttpStatusCode statusCode,
    string message,
    HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med.</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra AI-serveren, eller null hvis den ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
