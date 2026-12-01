using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.LocalAi;

public class LocalAiException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
