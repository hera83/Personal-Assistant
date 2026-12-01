using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Tei;

public class TeiException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
