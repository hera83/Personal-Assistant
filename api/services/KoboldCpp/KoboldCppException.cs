using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.KoboldCpp;

public class KoboldCppException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
