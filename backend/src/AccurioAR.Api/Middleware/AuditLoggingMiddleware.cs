namespace AccurioAR.Api.Middleware;

/// <summary>
/// Middleware that captures IP address and User-Agent for audit logging.
/// Stores values in HttpContext.Items for use by AuditLogService.
/// </summary>
public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLoggingMiddleware> _logger;

    public AuditLoggingMiddleware(RequestDelegate next, ILogger<AuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Capture IP address
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

        // Handle X-Forwarded-For header (for proxies/load balancers)
        if (context.Request.Headers.ContainsKey("X-Forwarded-For"))
        {
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                ipAddress = forwardedFor.Split(',')[0].Trim();
            }
        }

        // Capture User-Agent
        var userAgent = context.Request.Headers["User-Agent"].ToString();
        if (string.IsNullOrEmpty(userAgent))
        {
            userAgent = "Unknown";
        }

        // Store in HttpContext.Items for downstream use
        context.Items["AuditIPAddress"] = ipAddress;
        context.Items["AuditUserAgent"] = userAgent;

        _logger.LogDebug("Audit context captured: IP={IPAddress}, UserAgent={UserAgent}", ipAddress, userAgent);

        await _next(context);
    }
}

/// <summary>
/// Extension method for registering AuditLoggingMiddleware.
/// </summary>
public static class AuditLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuditLoggingMiddleware>();
    }
}
