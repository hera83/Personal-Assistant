using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.TabbyApi;

public class TabbyApiException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
