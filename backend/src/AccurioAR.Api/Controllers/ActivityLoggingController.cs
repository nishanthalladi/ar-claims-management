using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using AccurioAR.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccurioAR.Api.Controllers;

/// <summary>
/// Controller for activity logging operations.
/// Handles time entries, comments, and audit trail queries.
/// </summary>
[ApiController]
[Route("api/tasks")]
public class ActivityLoggingController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<ActivityLoggingController> _logger;

    public ActivityLoggingController(
        AppDbContext context,
        IAuditLogService auditLogService,
        ILogger<ActivityLoggingController> logger)
    {
        _context = context;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    /// <summary>
    /// Adds a time entry to a task.
    /// </summary>
    [HttpPost("{id}/time-entries")]
    [ProducesResponseType(typeof(TimeEntry), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddTimeEntry(Guid id, [FromBody] TimeEntryRequest request)
    {
        // Verify task exists
        var task = await _context.ClaimLineTasks.FindAsync(id);
        if (task == null)
        {
            return NotFound(new { error = "Task not found" });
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
            var timeEntry = new TimeEntry
            {
                Id = Guid.NewGuid(),
                ClaimLineTaskId = id,
                UserId = userId,
                DurationSeconds = request.DurationSeconds,
                Type = request.Type,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow,
                ClaimLineTask = task,
                User = (await _context.Users.FindAsync(userId))!
            };

            await _context.TimeEntries.AddAsync(timeEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Time entry added: TaskId={TaskId}, DurationSeconds={Duration}, Type={Type}",
                id, request.DurationSeconds, request.Type);

            return CreatedAtAction(nameof(GetTimeEntries), new { id }, timeEntry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding time entry for task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets all time entries for a task.
    /// </summary>
    [HttpGet("{id}/time-entries")]
    [ProducesResponseType(typeof(List<TimeEntry>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTimeEntries(Guid id)
    {
        try
        {
            var timeEntries = await _context.TimeEntries
                .Where(te => te.ClaimLineTaskId == id)
                .Include(te => te.User)
                .OrderByDescending(te => te.CreatedAt)
                .ToListAsync();

            return Ok(timeEntries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving time entries for task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Adds a comment/note to a task.
    /// </summary>
    [HttpPost("{id}/comments")]
    [ProducesResponseType(typeof(ActivityLog), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] CommentRequest request)
    {
        // Verify task exists
        var task = await _context.ClaimLineTasks.FindAsync(id);
        if (task == null)
        {
            return NotFound(new { error = "Task not found" });
        }

        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        // TODO: Get user ID from authentication claims
        var userId = Guid.NewGuid(); // Placeholder

        // Get audit context
        var ipAddress = HttpContext.Items["AuditIPAddress"]?.ToString() ?? "Unknown";
        var userAgent = HttpContext.Items["AuditUserAgent"]?.ToString() ?? "Unknown";

        try
        {
            await _auditLogService.LogActivityAsync(
                tenantId,
                "ClaimLineTask",
                id,
                "CommentAdded",
                null,
                System.Text.Json.JsonSerializer.Serialize(new { Comment = request.Comment }),
                userId,
                ipAddress,
                userAgent);

            _logger.LogInformation("Comment added to task {TaskId} by user {UserId}", id, userId);

            // Return the created activity log
            var activityLog = await _context.ActivityLogs
                .Where(al => al.EntityId == id && al.EntityType == "ClaimLineTask")
                .OrderByDescending(al => al.Timestamp)
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetAuditTrail), new { id }, activityLog);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding comment to task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets the complete audit trail for a task.
    /// </summary>
    [HttpGet("{id}/audit-trail")]
    [ProducesResponseType(typeof(List<ActivityLog>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditTrail(Guid id)
    {
        try
        {
            var auditTrail = await _auditLogService.GetAuditTrailAsync(id, "ClaimLineTask");

            return Ok(auditTrail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving audit trail for task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    public class TimeEntryRequest
    {
        public int DurationSeconds { get; set; }
        public string Type { get; set; } = "Timer"; // Timer or Manual
        public string? Notes { get; set; }
    }

    public class CommentRequest
    {
        public string Comment { get; set; } = string.Empty;
    }
}
