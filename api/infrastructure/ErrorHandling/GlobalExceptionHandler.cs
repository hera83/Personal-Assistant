using api.Infrastructure.AiAdapters;
using api.Infrastructure.Connections;
using api.Services.Mail;
using api.Services.Mcp;
using api.Services.SearXng;
using api.Services.WebPage;
using api.Services.WebPush;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace api.Infrastructure.ErrorHandling;

public class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, detail) = exception switch
        {
            // Alle AI-adaptere arver AiServerException og deler én case (aiservers.md regel 6).
            AiServerException ex => ((int)ex.StatusCode, ex.Message),
            // En gemt secret kan ikke læses: beskeden nævner kun konfigurationsnøglen (connections.md regel 5).
            ConnectionSecretException ex => (StatusCodes.Status500InternalServerError, ex.Message),
            SearXngException ex => ((int)ex.StatusCode, ex.Message),
            WebPageException ex => ((int)ex.StatusCode, ex.Message),
            McpException ex => ((int)ex.StatusCode, ex.Message),
            WebPushException ex => ((int)ex.StatusCode, ex.Message),
            MailException ex => ((int)ex.StatusCode, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, environment.IsDevelopment() ? exception.Message : null)
        };

        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        logger.Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, path);

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = statusCode, Detail = detail }
        });
    }
}
