using System.Net;

namespace api.Services.WebPush;

/// <summary>En fejl fra en push-tjeneste eller i opsætningen af Web Push med statuskoden, appen svarer med (services.md regel 14-15).</summary>
public class WebPushException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra push-tjenesten, eller null, hvis den ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
