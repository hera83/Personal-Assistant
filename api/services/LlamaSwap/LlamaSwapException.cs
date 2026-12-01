using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.LlamaSwap;

public class LlamaSwapException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
