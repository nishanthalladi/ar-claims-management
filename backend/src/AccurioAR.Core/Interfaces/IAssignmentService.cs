using AccurioAR.Core.Models;

namespace AccurioAR.Core.Interfaces;

/// <summary>
/// Service interface for automatic task assignment to AR Specialists.
/// Supports RoundRobin, Weighted, and LeastLoaded assignment methods.
/// </summary>
public interface IAssignmentService
{
    /// <summary>
    /// Auto-assigns tasks to users based on active assignment rules for the tenant.
    /// </summary>
    /// <param name="tasks">List of tasks to assign</param>
    /// <param name="tenantId">Tenant ID</param>
    /// <returns>Number of tasks assigned</returns>
    Task<int> AutoAssignAsync(List<ClaimLineTask> tasks, Guid tenantId);

    /// <summary>
    /// Assigns tasks using Round-Robin method.
    /// </summary>
    Task<int> AssignRoundRobinAsync(List<ClaimLineTask> tasks, List<Guid> targetUserIds);

    /// <summary>
    /// Assigns tasks using Weighted method (based on user capacity/skill).
    /// </summary>
    Task<int> AssignWeightedAsync(List<ClaimLineTask> tasks, Dictionary<Guid, int> userWeights);

    /// <summary>
    /// Assigns tasks using Least-Loaded method (user with fewest active tasks).
    /// </summary>
    Task<int> AssignLeastLoadedAsync(List<ClaimLineTask> tasks, List<Guid> targetUserIds, Guid tenantId);
}
