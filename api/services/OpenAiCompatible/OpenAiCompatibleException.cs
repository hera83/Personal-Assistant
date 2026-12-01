using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.OpenAiCompatible;

public class OpenAiCompatibleException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
