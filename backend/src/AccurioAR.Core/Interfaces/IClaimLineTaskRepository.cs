using AccurioAR.Core.Models;

namespace AccurioAR.Core.Interfaces;

/// <summary>
/// Repository interface for ClaimLineTask with specialized query methods.
/// </summary>
public interface IClaimLineTaskRepository : IRepository<ClaimLineTask>
{
    /// <summary>
    /// Gets tasks by filter criteria with pagination.
    /// </summary>
    Task<(IEnumerable<ClaimLineTask> Tasks, int TotalCount)> GetByFiltersAsync(
        Guid tenantId,
        string? status = null,
        Guid? assignedTo = null,
        string? priority = null,
        string? payorCode = null,
        DateTime? invoiceDateFrom = null,
        DateTime? invoiceDateTo = null,
        int pageNumber = 1,
        int pageSize = 50);

    /// <summary>
    /// Gets tasks assigned to a specific user.
    /// </summary>
    Task<(IEnumerable<ClaimLineTask> Tasks, int TotalCount)> GetMyTasksAsync(
        Guid userId,
        Guid tenantId,
        int pageNumber = 1,
        int pageSize = 50);

    /// <summary>
    /// Bulk updates the status of multiple tasks.
    /// </summary>
    Task<int> BulkUpdateStatusAsync(List<Guid> taskIds, string newStatus);

    /// <summary>
    /// Gets escalated tasks for a tenant.
    /// </summary>
    Task<IEnumerable<ClaimLineTask>> GetEscalatedTasksAsync(Guid tenantId);

    /// <summary>
    /// Gets task statistics for a tenant.
    /// </summary>
    Task<Dictionary<string, int>> GetTaskStatisticsAsync(Guid tenantId);
}
