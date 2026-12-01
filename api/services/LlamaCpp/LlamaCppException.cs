using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.LlamaCpp;

public class LlamaCppException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
