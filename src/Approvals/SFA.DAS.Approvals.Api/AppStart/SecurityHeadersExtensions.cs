using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SFA.DAS.Approvals.Api.Middleware;

namespace SFA.DAS.Approvals.Api.AppStart;

public static class SecurityHeadersExtensions
{
    public static IApplicationBuilder UseApprovalsSecurityHeaders(this IApplicationBuilder app)
    {
        if (!app.ApplicationServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            app.UseHsts();
        }

        return app.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
