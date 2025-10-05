using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using AccurioAR.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AccurioAR.Infrastructure.Services;

/// <summary>
/// Service for managing immutable audit logs for HIPAA compliance.
/// All audit entries are append-only with 6-year retention requirement.
/// </summary>
public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _context;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(AppDbContext context, ILogger<AuditLogService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogActivityAsync(
        Guid tenantId,
        string entityType,
        Guid entityId,
        string action,
        string? oldValues,
        string? newValues,
        Guid userId,
        string ipAddress,
        string userAgent)
    {
        var activityLog = new ActivityLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            OldValues = oldValues,
            NewValues = newValues,
            UserId = userId,
            Timestamp = DateTime.UtcNow,
            IPAddress = ipAddress,
            UserAgent = userAgent
        };

        await _context.ActivityLogs.AddAsync(activityLog);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Activity logged: {EntityType} {EntityId} - {Action} by User {UserId}",
            entityType, entityId, action, userId);
    }

    public async Task<IEnumerable<ActivityLog>> GetAuditTrailAsync(Guid entityId, string entityType)
    {
        return await _context.ActivityLogs
            .Where(al => al.EntityId == entityId && al.EntityType == entityType)
            .OrderByDescending(al => al.Timestamp)
            .Include(al => al.User)
            .ToListAsync();
    }

    public async Task<IEnumerable<ActivityLog>> GetUserActivityAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.ActivityLogs.Where(al => al.UserId == userId);

        if (fromDate.HasValue)
            query = query.Where(al => al.Timestamp >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(al => al.Timestamp <= toDate.Value);

        return await query
            .OrderByDescending(al => al.Timestamp)
            .Include(al => al.User)
            .ToListAsync();
    }

    public async Task<IEnumerable<ActivityLog>> GetTenantActivityAsync(Guid tenantId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.ActivityLogs.Where(al => al.TenantId == tenantId);

        if (fromDate.HasValue)
            query = query.Where(al => al.Timestamp >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(al => al.Timestamp <= toDate.Value);

        return await query
            .OrderByDescending(al => al.Timestamp)
            .Include(al => al.User)
            .ToListAsync();
    }
}
