using System.Security.Claims;
using ClinicPOS.Domain.Interfaces;

namespace ClinicPOS.Api.Middleware;

/// <summary>
/// Middleware that extracts the TenantId from the JWT claims
/// and sets it in the ITenantService for the current request scope.
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService)
    {
        // Try to get TenantId from JWT claims first
        var tenantClaim = context.User.FindFirst("TenantId");

        if (tenantClaim != null && Guid.TryParse(tenantClaim.Value, out var tenantId))
        {
            tenantService.SetCurrentTenantId(tenantId);
        }
        else
        {
            // Fallback: check X-Tenant-Id header (useful for testing)
            var headerValue = context.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            if (!string.IsNullOrEmpty(headerValue) && Guid.TryParse(headerValue, out var headerTenantId))
            {
                tenantService.SetCurrentTenantId(headerTenantId);
            }
        }

        await _next(context);
    }
}
