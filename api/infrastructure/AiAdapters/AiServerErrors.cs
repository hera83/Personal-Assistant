using System.Net;

namespace api.Infrastructure.AiAdapters;

/// <summary>Hvilke fejl fra en AI-server der går over af sig selv, så et nyt forsøg giver mening (step 87).</summary>
public static class AiServerErrors
{
    /// <summary>
    /// Forbigående: serveren kunne ikke nås, stoppede midt i svaret eller svarede uforståeligt (502), er optaget (503), eller den fejlede selv (500
    /// fra serveren, fx Ollamas "model runner has unexpectedly stopped"). Ikke forbigående: en afvist nøgle eller manglende rettigheder (401 og 403
    /// fra serveren, som adapterne gør til 502 og 403), en model, der ikke findes (404), et ugyldigt kald (400), en timeout (504, et nyt forsøg ville
    /// vente lige så længe igen), manglende konfiguration (500 uden svar fra serveren) og funktioner, serveren ikke har (501).
    /// </summary>
    public static bool IsTransient(AiServerException exception) => exception.StatusCode switch
    {
        HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable =>
            exception.UpstreamStatusCode is null || (int)exception.UpstreamStatusCode.Value >= 500,
        HttpStatusCode.InternalServerError => exception.UpstreamStatusCode is HttpStatusCode.InternalServerError,
        _ => false
    };
}
