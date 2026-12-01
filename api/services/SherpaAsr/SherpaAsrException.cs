using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.SherpaAsr;

/// <summary>Fejl i den indbyggede talegenkendelse. Arver AiServerException, så GlobalExceptionHandler allerede svarer med statuskoden.</summary>
public class SherpaAsrException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
