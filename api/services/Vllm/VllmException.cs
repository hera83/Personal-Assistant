using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Vllm;

public class VllmException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
