namespace ServeDigital.Api.Middleware;

/// <summary>
/// Applies defensive security response headers on every HTTP response.
/// Doc 06 §9 — Security considerations: restrict browser-side attack surface
/// (clickjacking, MIME-sniffing, information disclosure, cross-origin leakage).
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Prevent the browser from guessing the MIME type (MIME sniffing attacks)
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";

        // Block page from being loaded in iframes (clickjacking)
        context.Response.Headers["X-Frame-Options"] = "DENY";

        // Limit referrer information sent to third parties
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        // Restrict access to powerful browser features
        context.Response.Headers["Permissions-Policy"] =
            "camera=(), microphone=(), geolocation=(), payment=()";

        // Content-Security-Policy: API-only — no inline scripts/styles needed
        // 'none' for most directives; allow self for API schema endpoint
        context.Response.Headers["Content-Security-Policy"] =
            "default-src 'none'; frame-ancestors 'none'; form-action 'self';";

        // Remove the Server header to avoid leaking platform details
        context.Response.Headers.Remove("Server");
        context.Response.Headers.Remove("X-Powered-By");

        await _next(context);
    }
}

/// <summary>Extension method to register <see cref="SecurityHeadersMiddleware"/>.</summary>
public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        => app.UseMiddleware<SecurityHeadersMiddleware>();
}
