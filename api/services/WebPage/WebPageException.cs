using System.Net;

namespace api.Services.WebPage;

/// <summary>
/// En webside, der ikke kan læses, oversat efter services.md regel 15. Beskeden kan gives til sprogmodellen (tools.md), så den må
/// aldrig indeholde secrets. GlobalExceptionHandler svarer med StatusCode.
/// </summary>
public class WebPageException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra websiden, eller null hvis den ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
