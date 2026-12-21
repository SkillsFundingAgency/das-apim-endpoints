using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SFA.DAS.Approvals.Api.Middleware;

public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XFrameOptions = "DENY";
        headers.XContentTypeOptions = "nosniff";
        headers["X-Permitted-Cross-Domain-Policies"] = "none";
        headers.XXSSProtection = "0";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

        // Swagger UI is served at the root and loads its own scripts and styles.
        headers.ContentSecurityPolicy = context.Request.Path.Equals("/index.html")
            ? "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'"
            : "default-src 'none'; frame-ancestors 'none'";

        context.Response.OnStarting(() =>
        {
            headers.Remove("X-Powered-By");
            headers.Remove("Request-Context");
            return Task.CompletedTask;
        });

        return next(context);
    }
}
