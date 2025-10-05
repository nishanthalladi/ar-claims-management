using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using AccurioAR.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AccurioAR.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for ClaimLineTask with specialized query methods.
/// Includes optimized queries using indexes defined in AppDbContext.
/// </summary>
public class ClaimLineTaskRepository : Repository<ClaimLineTask>, IClaimLineTaskRepository
{
    public ClaimLineTaskRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<(IEnumerable<ClaimLineTask> Tasks, int TotalCount)> GetByFiltersAsync(
        Guid tenantId,
        string? status = null,
        Guid? assignedTo = null,
        string? priority = null,
        string? payorCode = null,
        DateTime? invoiceDateFrom = null,
        DateTime? invoiceDateTo = null,
        int pageNumber = 1,
        int pageSize = 50)
    {
        var query = _dbSet.AsQueryable();

        // Apply filters
        query = query.Where(t => t.TenantId == tenantId);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(t => t.ClaimStatus == status);

        if (assignedTo.HasValue)
            query = query.Where(t => t.AssignedTo == assignedTo.Value);

        if (!string.IsNullOrEmpty(priority))
            query = query.Where(t => t.Priority == priority);

        if (!string.IsNullOrEmpty(payorCode))
            query = query.Where(t => t.PayorCode == payorCode);

        if (invoiceDateFrom.HasValue)
            query = query.Where(t => t.InvoiceDate >= invoiceDateFrom.Value);

        if (invoiceDateTo.HasValue)
            query = query.Where(t => t.InvoiceDate <= invoiceDateTo.Value);

        // Get total count
        var totalCount = await query.CountAsync();

        // Apply pagination and ordering
        var tasks = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (tasks, totalCount);
    }

    public async Task<(IEnumerable<ClaimLineTask> Tasks, int TotalCount)> GetMyTasksAsync(
        Guid userId,
        Guid tenantId,
        int pageNumber = 1,
        int pageSize = 50)
    {
        var query = _dbSet
            .Where(t => t.TenantId == tenantId && t.AssignedTo == userId)
            .Where(t => t.ClaimStatus != "Completed"); // Show only active tasks

        var totalCount = await query.CountAsync();

        var tasks = await query
            .OrderByDescending(t => t.Priority == "Urgent")
            .ThenByDescending(t => t.Priority == "High")
            .ThenByDescending(t => t.Escalated)
            .ThenBy(t => t.InvoiceDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (tasks, totalCount);
    }

    public async Task<int> BulkUpdateStatusAsync(List<Guid> taskIds, string newStatus)
    {
        var tasks = await _dbSet
            .Where(t => taskIds.Contains(t.Id))
            .ToListAsync();

        foreach (var task in tasks)
        {
            task.ClaimStatus = newStatus;
            task.UpdatedAt = DateTime.UtcNow;
        }

        return await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<ClaimLineTask>> GetEscalatedTasksAsync(Guid tenantId)
    {
        return await _dbSet
            .Where(t => t.TenantId == tenantId && t.Escalated)
            .OrderByDescending(t => t.EscalatedAt)
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> GetTaskStatisticsAsync(Guid tenantId)
    {
        var tasks = await _dbSet
            .Where(t => t.TenantId == tenantId)
            .GroupBy(t => t.ClaimStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return tasks.ToDictionary(x => x.Status, x => x.Count);
    }
}
