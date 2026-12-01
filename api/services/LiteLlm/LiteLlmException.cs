using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.LiteLlm;

public class LiteLlmException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
