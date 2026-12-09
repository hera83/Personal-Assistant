namespace web.Infrastructure.Security;

/// <summary>
/// Sikkerheds-headers på alle svar, også fejl- og statussider (headers sættes, når svaret starter).
/// CSP tillader kun filer fra egen side: ingen inline-scripts, ingen inline-styles og ingen CDN'er.
/// HSTS sættes af reverse proxyen, fordi TLS slutter dér.
/// Én side har sin egen, snævrere CSP (step 99): <see cref="DiagramFramePath"/>, rammen, der tegner Mermaid-diagrammer. Mermaid bygger sit SVG med
/// inline-styles, som resten af appen ikke tillader, så tegningen sker i en skjult <c>&lt;iframe sandbox="allow-scripts"&gt;</c> uden adgang til siden, cookies og
/// netværket. Alle andre sider har præcis den CSP, de altid har haft.
/// </summary>
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data: blob:; font-src 'self'; " +
        "connect-src 'self'; media-src 'self' blob:; worker-src 'self'; manifest-src 'self'; object-src 'none'; " +
        "frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    /// <summary>Rammen, der tegner Mermaid (<c>js/diagram-frame.js</c>). Den ligger i en sandboxed iframe på procesdiagrammer i chatten.</summary>
    public const string DiagramFramePath = "/diagram-frame.html";

    /// <summary>
    /// CSP for rammen: ingen netværk (<c>connect-src 'none'</c>), ingen formularer, kun egne scripts (Mermaid og rammens script) og inline-styles, som Mermaid
    /// skal bruge til at tegne. Rammen må kun ligge i en side fra samme oprindelse.
    /// </summary>
    public const string DiagramFrameContentSecurityPolicy =
        "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src data:; font-src data:; connect-src 'none'; " +
        "frame-ancestors 'self'; base-uri 'none'; form-action 'none'";

    // Mikrofonen må kun bruges af appens egne sider. Alt andet er slået fra.
    public const string PermissionsPolicy = "microphone=(self), camera=(), geolocation=(), payment=(), usb=()";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            var isDiagramFrame = context.Request.Path.Equals(DiagramFramePath, StringComparison.OrdinalIgnoreCase);
            headers.ContentSecurityPolicy = isDiagramFrame ? DiagramFrameContentSecurityPolicy : ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = isDiagramFrame ? "SAMEORIGIN" : "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = PermissionsPolicy;
            return Task.CompletedTask;
        });

        return next(context);
    }
}
