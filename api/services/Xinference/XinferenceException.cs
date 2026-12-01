using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Xinference;

public class XinferenceException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
