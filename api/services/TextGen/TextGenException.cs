using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.TextGen;

public class TextGenException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
