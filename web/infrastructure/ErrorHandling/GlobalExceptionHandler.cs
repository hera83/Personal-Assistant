using web.Services.AssistantApi;
using Microsoft.AspNetCore.Diagnostics;

namespace web.Infrastructure.ErrorHandling;

public class GlobalExceptionHandler(
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, _) = exception switch
        {
            AssistantApiException ex => ((int)ex.StatusCode, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, environment.IsDevelopment() ? exception.Message : null)
        };

        // Request.Path er allerede skrevet om til /Home/Error. Den oprindelige sti ligger i featuren.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        logger.Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, path);

        httpContext.Response.StatusCode = statusCode;

        // Websider får altid fejlsiden fra UseExceptionHandler.
        return ValueTask.FromResult(false);
    }
}
