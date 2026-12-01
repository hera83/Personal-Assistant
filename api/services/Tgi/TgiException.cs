using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Tgi;

public class TgiException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
