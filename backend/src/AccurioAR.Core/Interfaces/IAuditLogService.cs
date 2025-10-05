using AccurioAR.Core.Models;

namespace AccurioAR.Core.Interfaces;

/// <summary>
/// Service interface for managing immutable audit logs (HIPAA compliance).
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Logs an activity to the audit trail.
    /// </summary>
    Task LogActivityAsync(
        Guid tenantId,
        string entityType,
        Guid entityId,
        string action,
        string? oldValues,
        string? newValues,
        Guid userId,
        string ipAddress,
        string userAgent);

    /// <summary>
    /// Gets the audit trail for a specific entity.
    /// </summary>
    Task<IEnumerable<ActivityLog>> GetAuditTrailAsync(Guid entityId, string entityType);

    /// <summary>
    /// Gets audit logs for a specific user.
    /// </summary>
    Task<IEnumerable<ActivityLog>> GetUserActivityAsync(Guid userId, DateTime? fromDate = null, DateTime? toDate = null);

    /// <summary>
    /// Gets audit logs for a specific tenant.
    /// </summary>
    Task<IEnumerable<ActivityLog>> GetTenantActivityAsync(Guid tenantId, DateTime? fromDate = null, DateTime? toDate = null);
}
