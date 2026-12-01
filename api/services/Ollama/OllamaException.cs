using System.Net;
using api.Infrastructure.AiAdapters;

namespace api.Services.Ollama;

public class OllamaException(HttpStatusCode statusCode, string message, HttpStatusCode? upstreamStatusCode = null)
    : AiServerException(statusCode, message, upstreamStatusCode);
