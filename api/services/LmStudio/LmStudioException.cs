using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.LmStudio;

public class LmStudioException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
