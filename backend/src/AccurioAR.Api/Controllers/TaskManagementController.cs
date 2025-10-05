using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace AccurioAR.Api.Controllers;

/// <summary>
/// Controller for task management operations.
/// Handles task queries, updates, and bulk operations.
/// </summary>
[ApiController]
[Route("api/tasks")]
public class TaskManagementController : ControllerBase
{
    private readonly IClaimLineTaskRepository _taskRepository;
    private readonly ILogger<TaskManagementController> _logger;

    public TaskManagementController(
        IClaimLineTaskRepository taskRepository,
        ILogger<TaskManagementController> logger)
    {
        _taskRepository = taskRepository;
        _logger = logger;
    }

    /// <summary>
    /// Gets tasks with optional filters and pagination.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(TaskListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTasks(
        [FromQuery] string? status = null,
        [FromQuery] Guid? assignedTo = null,
        [FromQuery] string? priority = null,
        [FromQuery] string? payorCode = null,
        [FromQuery] DateTime? invoiceDateFrom = null,
        [FromQuery] DateTime? invoiceDateTo = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        try
        {
            var (tasks, totalCount) = await _taskRepository.GetByFiltersAsync(
                tenantId,
                status,
                assignedTo,
                priority,
                payorCode,
                invoiceDateFrom,
                invoiceDateTo,
                pageNumber,
                pageSize);

            return Ok(new TaskListResponse
            {
                Tasks = tasks.ToList(),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving tasks for tenant {TenantId}", tenantId);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets a specific task by ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClaimLineTask), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTask(Guid id)
    {
        try
        {
            var task = await _taskRepository.GetByIdAsync(id);

            if (task == null)
            {
                return NotFound(new { error = "Task not found" });
            }

            return Ok(task);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Gets tasks assigned to the current user (My Tasks).
    /// </summary>
    [HttpGet("my-tasks")]
    [ProducesResponseType(typeof(TaskListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyTasks(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        // Get tenant ID from HttpContext
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        // TODO: Get user ID from authentication claims
        var userId = Guid.NewGuid(); // Placeholder

        try
        {
            var (tasks, totalCount) = await _taskRepository.GetMyTasksAsync(userId, tenantId, pageNumber, pageSize);

            return Ok(new TaskListResponse
            {
                Tasks = tasks.ToList(),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving my tasks for user {UserId}", userId);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Updates a task.
    /// </summary>
    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(ClaimLineTask), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTask(Guid id, [FromBody] TaskUpdateRequest request)
    {
        try
        {
            var task = await _taskRepository.GetByIdAsync(id);

            if (task == null)
            {
                return NotFound(new { error = "Task not found" });
            }

            // Update fields
            if (!string.IsNullOrEmpty(request.ClaimStatus))
                task.ClaimStatus = request.ClaimStatus;

            if (!string.IsNullOrEmpty(request.Priority))
                task.Priority = request.Priority;

            if (request.AssignedTo.HasValue)
                task.AssignedTo = request.AssignedTo.Value;

            if (!string.IsNullOrEmpty(request.ResolutionCategory))
                task.ResolutionCategory = request.ResolutionCategory;

            if (!string.IsNullOrEmpty(request.Notes))
                task.Notes = request.Notes;

            task.UpdatedAt = DateTime.UtcNow;

            await _taskRepository.UpdateAsync(task);
            await _taskRepository.SaveChangesAsync();

            _logger.LogInformation("Task updated: {TaskId}", id);

            return Ok(task);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating task {TaskId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Bulk updates multiple tasks.
    /// </summary>
    [HttpPost("bulk-update")]
    [ProducesResponseType(typeof(BulkUpdateResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> BulkUpdateTasks([FromBody] BulkUpdateRequest request)
    {
        if (request.TaskIds == null || !request.TaskIds.Any())
        {
            return BadRequest(new { error = "No task IDs provided" });
        }

        try
        {
            var updatedCount = await _taskRepository.BulkUpdateStatusAsync(request.TaskIds, request.NewStatus);

            _logger.LogInformation("Bulk updated {Count} tasks to status {Status}", updatedCount, request.NewStatus);

            return Ok(new BulkUpdateResponse
            {
                UpdatedCount = updatedCount,
                Message = $"{updatedCount} tasks updated successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error bulk updating tasks");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    public class TaskListResponse
    {
        public List<ClaimLineTask> Tasks { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
    }

    public class TaskUpdateRequest
    {
        public string? ClaimStatus { get; set; }
        public string? Priority { get; set; }
        public Guid? AssignedTo { get; set; }
        public string? ResolutionCategory { get; set; }
        public string? Notes { get; set; }
    }

    public class BulkUpdateRequest
    {
        public List<Guid> TaskIds { get; set; } = new();
        public string NewStatus { get; set; } = string.Empty;
    }

    public class BulkUpdateResponse
    {
        public int UpdatedCount { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
