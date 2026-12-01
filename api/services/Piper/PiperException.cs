using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Piper;

public class PiperException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
