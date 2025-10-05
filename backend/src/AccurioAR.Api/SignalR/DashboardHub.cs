using Microsoft.AspNetCore.SignalR;

namespace AccurioAR.Api.SignalR;

/// <summary>
/// SignalR hub for real-time dashboard updates.
/// Clients can subscribe to tenant-specific groups to receive updates.
/// </summary>
public class DashboardHub : Hub
{
    private readonly ILogger<DashboardHub> _logger;

    public DashboardHub(ILogger<DashboardHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Joins a tenant group to receive tenant-specific updates.
    /// </summary>
    public async Task JoinTenantGroup(string tenantId)
    {
        var groupName = $"tenant-{tenantId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} joined tenant group {GroupName}",
            Context.ConnectionId, groupName);

        await Clients.Caller.SendAsync("JoinedGroup", groupName);
    }

    /// <summary>
    /// Leaves a tenant group.
    /// </summary>
    public async Task LeaveTenantGroup(string tenantId)
    {
        var groupName = $"tenant-{tenantId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} left tenant group {GroupName}",
            Context.ConnectionId, groupName);

        await Clients.Caller.SendAsync("LeftGroup", groupName);
    }

    /// <summary>
    /// Joins a user-specific group for personal notifications.
    /// </summary>
    public async Task JoinUserGroup(string userId)
    {
        var groupName = $"user-{userId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation(
            "Client {ConnectionId} joined user group {GroupName}",
            Context.ConnectionId, groupName);

        await Clients.Caller.SendAsync("JoinedGroup", groupName);
    }

    /// <summary>
    /// Called when a client connects.
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Called when a client disconnects.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception != null)
        {
            _logger.LogError(exception, "Client disconnected with error: {ConnectionId}", Context.ConnectionId);
        }
        else
        {
            _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Broadcasts a task update to all clients in a tenant group.
    /// Called from services/controllers when a task changes.
    /// </summary>
    public async Task NotifyTaskUpdate(string tenantId, object taskUpdate)
    {
        var groupName = $"tenant-{tenantId}";
        await Clients.Group(groupName).SendAsync("TaskUpdated", taskUpdate);

        _logger.LogDebug("Task update sent to group {GroupName}", groupName);
    }

    /// <summary>
    /// Broadcasts dashboard metrics update.
    /// </summary>
    public async Task NotifyMetricsUpdate(string tenantId, object metrics)
    {
        var groupName = $"tenant-{tenantId}";
        await Clients.Group(groupName).SendAsync("MetricsUpdated", metrics);

        _logger.LogDebug("Metrics update sent to group {GroupName}", groupName);
    }
}
