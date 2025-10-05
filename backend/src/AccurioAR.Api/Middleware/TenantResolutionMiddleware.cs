using AccurioAR.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AccurioAR.Api.Middleware;

/// <summary>
/// Middleware that resolves the current tenant from the subdomain in the request Host header.
/// Example: lincare.app.com → TenantId for "lincare"
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        // Check for X-Tenant-Id header first (for development/testing)
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantIdHeader)
            && Guid.TryParse(tenantIdHeader, out var tenantIdFromHeader))
        {
            var tenant = await dbContext.Tenants
                .FirstOrDefaultAsync(t => t.Id == tenantIdFromHeader && t.IsActive);

            if (tenant != null)
            {
                context.Items["TenantId"] = tenant.Id;
                context.Items["Tenant"] = tenant;
                _logger.LogDebug("Resolved tenant from X-Tenant-Id header: {TenantId}", tenant.Id);
                await _next(context);
                return;
            }
        }

        var host = context.Request.Host.Host;

        // Extract subdomain (e.g., "lincare" from "lincare.app.com")
        var subdomain = ExtractSubdomain(host);

        if (!string.IsNullOrEmpty(subdomain))
        {
            // Lookup tenant by subdomain
            var tenant = await dbContext.Tenants
                .FirstOrDefaultAsync(t => t.Subdomain == subdomain && t.IsActive);

            if (tenant != null)
            {
                // Store tenant ID in HttpContext.Items for downstream use
                context.Items["TenantId"] = tenant.Id;
                context.Items["Tenant"] = tenant;

                _logger.LogDebug("Resolved tenant: {TenantId} for subdomain: {Subdomain}", tenant.Id, subdomain);
            }
            else
            {
                _logger.LogWarning("Tenant not found for subdomain: {Subdomain}", subdomain);
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsJsonAsync(new { error = "Tenant not found or inactive" });
                return;
            }
        }
        else
        {
            // No subdomain found - allow for base domain access (system admin)
            _logger.LogDebug("No subdomain found in host: {Host}", host);
        }

        await _next(context);
    }

    private string? ExtractSubdomain(string host)
    {
        // Remove port if present
        var hostWithoutPort = host.Split(':')[0];

        // Split by dots
        var parts = hostWithoutPort.Split('.');

        // If we have at least 3 parts (e.g., subdomain.domain.com), extract subdomain
        if (parts.Length >= 3)
        {
            return parts[0].ToLowerInvariant();
        }

        // Special case for localhost development (e.g., lincare.localhost)
        if (parts.Length == 2 && parts[1] == "localhost")
        {
            return parts[0].ToLowerInvariant();
        }

        return null;
    }
}

/// <summary>
/// Extension method for registering TenantResolutionMiddleware.
/// </summary>
public static class TenantResolutionMiddlewareExtensions
{
    public static IApplicationBuilder UseTenantResolution(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<TenantResolutionMiddleware>();
    }
}
