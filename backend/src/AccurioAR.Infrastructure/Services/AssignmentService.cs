using System.Text.Json;
using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using AccurioAR.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AccurioAR.Infrastructure.Services;

/// <summary>
/// Service for automatic task assignment with multiple assignment strategies.
/// </summary>
public class AssignmentService : IAssignmentService
{
    private readonly AppDbContext _context;
    private readonly ILogger<AssignmentService> _logger;

    public AssignmentService(AppDbContext context, ILogger<AssignmentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> AutoAssignAsync(List<ClaimLineTask> tasks, Guid tenantId)
    {
        // Get active assignment rules for tenant, ordered by priority
        var assignmentRules = await _context.AssignmentRules
            .Where(ar => ar.TenantId == tenantId && ar.IsActive)
            .OrderByDescending(ar => ar.Id) // Assuming priority is implicit by order
            .ToListAsync();

        if (!assignmentRules.Any())
        {
            _logger.LogWarning("No active assignment rules found for tenant: {TenantId}", tenantId);
            return 0;
        }

        var assignedCount = 0;

        foreach (var rule in assignmentRules)
        {
            // Parse target user IDs from JSON
            var targetUserIds = JsonSerializer.Deserialize<List<Guid>>(rule.TargetUserIds) ?? new List<Guid>();

            if (!targetUserIds.Any())
            {
                _logger.LogWarning("No target users configured for assignment rule: {RuleId}", rule.Id);
                continue;
            }

            // Apply assignment based on method
            int assigned = rule.Method switch
            {
                "RoundRobin" => await AssignRoundRobinAsync(tasks, targetUserIds),
                "LeastLoaded" => await AssignLeastLoadedAsync(tasks, targetUserIds, tenantId),
                "Weighted" => await AssignWeightedAsync(tasks, targetUserIds.ToDictionary(id => id, id => 1)),
                _ => 0
            };

            assignedCount += assigned;

            _logger.LogInformation(
                "Assigned {Count} tasks using {Method} for rule {RuleId}",
                assigned, rule.Method, rule.Id);
        }

        return assignedCount;
    }

    public async Task<int> AssignRoundRobinAsync(List<ClaimLineTask> tasks, List<Guid> targetUserIds)
    {
        if (!targetUserIds.Any() || !tasks.Any())
            return 0;

        var assignedCount = 0;
        var userIndex = 0;

        foreach (var task in tasks)
        {
            if (task.AssignedTo == null) // Only assign unassigned tasks
            {
                task.AssignedTo = targetUserIds[userIndex];
                task.UpdatedAt = DateTime.UtcNow;
                assignedCount++;

                // Move to next user in round-robin
                userIndex = (userIndex + 1) % targetUserIds.Count;
            }
        }

        await _context.SaveChangesAsync();

        return assignedCount;
    }

    public async Task<int> AssignWeightedAsync(List<ClaimLineTask> tasks, Dictionary<Guid, int> userWeights)
    {
        if (!userWeights.Any() || !tasks.Any())
            return 0;

        var assignedCount = 0;

        // Calculate total weight
        var totalWeight = userWeights.Values.Sum();

        // Create weighted distribution
        var weightedUsers = new List<Guid>();
        foreach (var (userId, weight) in userWeights)
        {
            for (int i = 0; i < weight; i++)
            {
                weightedUsers.Add(userId);
            }
        }

        var userIndex = 0;

        foreach (var task in tasks)
        {
            if (task.AssignedTo == null)
            {
                task.AssignedTo = weightedUsers[userIndex % weightedUsers.Count];
                task.UpdatedAt = DateTime.UtcNow;
                assignedCount++;
                userIndex++;
            }
        }

        await _context.SaveChangesAsync();

        return assignedCount;
    }

    public async Task<int> AssignLeastLoadedAsync(List<ClaimLineTask> tasks, List<Guid> targetUserIds, Guid tenantId)
    {
        if (!targetUserIds.Any() || !tasks.Any())
            return 0;

        // Get current task counts for each user
        var userTaskCounts = await _context.ClaimLineTasks
            .Where(t => t.TenantId == tenantId && targetUserIds.Contains(t.AssignedTo!.Value))
            .Where(t => t.ClaimStatus != "Completed")
            .GroupBy(t => t.AssignedTo)
            .Select(g => new { UserId = g.Key!.Value, Count = g.Count() })
            .ToListAsync();

        // Create dictionary with counts (initialize all users to 0)
        var userCounts = targetUserIds.ToDictionary(id => id, id => 0);
        foreach (var userCount in userTaskCounts)
        {
            userCounts[userCount.UserId] = userCount.Count;
        }

        var assignedCount = 0;

        foreach (var task in tasks)
        {
            if (task.AssignedTo == null)
            {
                // Find user with least tasks
                var leastLoadedUser = userCounts.OrderBy(kvp => kvp.Value).First();

                task.AssignedTo = leastLoadedUser.Key;
                task.UpdatedAt = DateTime.UtcNow;
                assignedCount++;

                // Increment count for this user
                userCounts[leastLoadedUser.Key]++;
            }
        }

        await _context.SaveChangesAsync();

        return assignedCount;
    }
}
