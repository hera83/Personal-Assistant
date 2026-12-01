using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Sglang;

public class SglangException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
