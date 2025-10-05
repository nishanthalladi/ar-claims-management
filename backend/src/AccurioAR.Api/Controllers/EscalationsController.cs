using AccurioAR.Core.Interfaces;
using AccurioAR.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccurioAR.Api.Controllers;

/// <summary>
/// Controller for task escalation operations.
/// Handles escalating tasks to managers and de-escalation.
/// </summary>
[ApiController]
[Route("api/tasks")]
public class EscalationsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IClaimLineTaskRepository _taskRepository;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<EscalationsController> _logger;

    public EscalationsController(
        AppDbContext context,
        IClaimLineTaskRepository taskRepository,
        INotificationService notificationService,
        IAuditLogService auditLogService,
        ILogger<EscalationsController> logger)
    {
        _context = context;
        _taskRepository = taskRepository;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    /// <summary>
    /// Escalates a task to a manager.
    /// </summary>
    [HttpPost("{id}/escalate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EscalateTask(Guid id, [FromBody] EscalateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Justification))
        {
            return BadRequest(new { error = "Escalation justification is required" });
        }

        // Get task
        var task = await _context.ClaimLineTasks.FindAsync(id);
        if (task == null)
        {
            return NotFound(new { error = "Task not found" });
        }

        if (task.Escalated)
        {
            return BadRequest(new { error = "Task is already escalated" });
        }

        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        // TODO: Get user ID from authentication claims
        var userId = Guid.NewGuid(); // Placeholder

        try
        {
            // Update task
            task.Escalated = true;
            task.EscalationJustification = request.Justification;
            task.EscalatedAt = DateTime.UtcNow;
            task.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Log activity
            var ipAddress = HttpContext.Items["AuditIPAddress"]?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Items["AuditUserAgent"]?.ToString() ?? "Unknown";

            await _auditLogService.LogActivityAsync(
                tenantId,
                "ClaimLineTask",
                id,
                "Escalated",
                null,
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    Escalated = true,
                    Justification = request.Justification,
                    EscalatedAt = task.EscalatedAt,
                    EscalatedBy = userId
                }),
                userId,
                ipAddress,
                userAgent);

            // Send notification to manager
            // TODO: Determine manager from tenant/assignment rules
            var managerId = Guid.NewGuid(); // Placeholder
            await _notificationService.SendEscalationNotificationAsync(id, managerId, request.Justification);

            _logger.LogInformation(
                "Task escalated: TaskId={TaskId}, EscalatedBy={UserId}, Justification={Justification}",
                id, userId, request.Justification);

            return Ok(new
            {
                message = "Task escalated successfully",
                taskId = id,
                escalatedAt = task.EscalatedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error escalating task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// De-escalates a task (removes escalation).
    /// </summary>
    [HttpDelete("{id}/escalate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeEscalateTask(Guid id)
    {
        // Get task
        var task = await _context.ClaimLineTasks.FindAsync(id);
        if (task == null)
        {
            return NotFound(new { error = "Task not found" });
        }

        if (!task.Escalated)
        {
            return BadRequest(new { error = "Task is not escalated" });
        }

        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        // TODO: Get user ID from authentication claims
        var userId = Guid.NewGuid(); // Placeholder

        try
        {
            // Update task
            task.Escalated = false;
            task.EscalationJustification = null;
            task.EscalatedAt = null;
            task.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Log activity
            var ipAddress = HttpContext.Items["AuditIPAddress"]?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Items["AuditUserAgent"]?.ToString() ?? "Unknown";

            await _auditLogService.LogActivityAsync(
                tenantId,
                "ClaimLineTask",
                id,
                "DeEscalated",
                null,
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    Escalated = false,
                    DeEscalatedBy = userId
                }),
                userId,
                ipAddress,
                userAgent);

            _logger.LogInformation("Task de-escalated: TaskId={TaskId}, DeEscalatedBy={UserId}", id, userId);

            return Ok(new
            {
                message = "Task de-escalated successfully",
                taskId = id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error de-escalating task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets all escalated tasks for the tenant (manager view).
    /// </summary>
    [HttpGet("/api/escalations")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEscalatedTasks()
    {
        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        try
        {
            var escalatedTasks = await _taskRepository.GetEscalatedTasksAsync(tenantId);

            return Ok(new
            {
                tasks = escalatedTasks,
                count = escalatedTasks.Count()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving escalated tasks for tenant {TenantId}", tenantId);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    public class EscalateRequest
    {
        public string Justification { get; set; } = string.Empty;
    }
}
