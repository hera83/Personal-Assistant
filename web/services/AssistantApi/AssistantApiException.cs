using System.Net;

namespace web.Services.AssistantApi;

/// <summary>
/// Uventede fejl fra api: kan ikke nås (502), timeout (504), afvist nøgle (502), manglende konfiguration (500) og 5xx fra api.
/// 400, 403, 404 og 409 er forventede udfald og returneres som ApiResult i stedet (web/.claude/CLAUDE.md).
/// </summary>
public class AssistantApiException(
    HttpStatusCode statusCode,
    string message,
    HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra api, eller null hvis api ikke kunne nås.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
