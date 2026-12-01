namespace web.Infrastructure.Security;

/// <summary>
/// Sikkerheds-headers på alle svar, også fejl- og statussider (headers sættes, når svaret starter).
/// CSP tillader kun filer fra egen side: ingen inline-scripts, ingen inline-styles og ingen CDN'er.
/// HSTS sættes af reverse proxyen, fordi TLS slutter dér.
/// </summary>
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; font-src 'self'; " +
        "connect-src 'self'; media-src 'self' blob:; worker-src 'self'; manifest-src 'self'; object-src 'none'; " +
        "frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    // Mikrofonen må kun bruges af appens egne sider. Alt andet er slået fra.
    public const string PermissionsPolicy = "microphone=(self), camera=(), geolocation=(), payment=(), usb=()";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = PermissionsPolicy;
            return Task.CompletedTask;
        });

        return next(context);
    }
}
