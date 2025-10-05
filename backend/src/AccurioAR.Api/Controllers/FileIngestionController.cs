using AccurioAR.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AccurioAR.Api.Controllers;

/// <summary>
/// Controller for file upload and ingestion operations.
/// Handles CSV file uploads and processing status checks.
/// </summary>
[ApiController]
[Route("api/uploads")]
public class FileIngestionController : ControllerBase
{
    private readonly IFileIngestionService _fileIngestionService;
    private readonly ILogger<FileIngestionController> _logger;

    public FileIngestionController(
        IFileIngestionService fileIngestionService,
        ILogger<FileIngestionController> logger)
    {
        _fileIngestionService = fileIngestionService;
        _logger = logger;
    }

    /// <summary>
    /// Uploads a CSV file for processing.
    /// </summary>
    /// <param name="file">CSV file to upload</param>
    /// <returns>File upload ID</returns>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No file uploaded" });
        }

        // Validate file extension
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".csv")
        {
            return BadRequest(new { error = "Only CSV files are supported" });
        }

        // Validate file size (max 100MB)
        if (file.Length > 100 * 1024 * 1024)
        {
            return BadRequest(new { error = "File size exceeds 100MB limit" });
        }

        // Get tenant ID from HttpContext (set by TenantResolutionMiddleware)
        if (!HttpContext.Items.TryGetValue("TenantId", out var tenantIdObj) || tenantIdObj is not Guid tenantId)
        {
            return BadRequest(new { error = "Tenant not found" });
        }

        // TODO: Get user ID from authentication claims
        var userId = Guid.NewGuid(); // Placeholder for now

        try
        {
            using var stream = file.OpenReadStream();
            var fileUploadId = await _fileIngestionService.UploadFileAsync(stream, file.FileName, tenantId, userId);

            _logger.LogInformation(
                "File uploaded successfully: FileUploadId={FileUploadId}, FileName={FileName}, TenantId={TenantId}",
                fileUploadId, file.FileName, tenantId);

            return Ok(new UploadResponse
            {
                FileUploadId = fileUploadId,
                FileName = file.FileName,
                Status = "Pending",
                Message = "File uploaded successfully and queued for processing"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file: {FileName}", file.FileName);
            return StatusCode(500, new { error = "Internal server error", details = ex.Message });
        }
    }

    /// <summary>
    /// Gets the processing status of an uploaded file.
    /// </summary>
    /// <param name="id">File upload ID</param>
    /// <returns>File upload status</returns>
    [HttpGet("{id}/status")]
    [ProducesResponseType(typeof(FileUploadStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id)
    {
        try
        {
            var status = await _fileIngestionService.GetFileUploadStatusAsync(id);

            return Ok(status);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("File upload not found: {FileUploadId}", id);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file upload status: {FileUploadId}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    public class UploadResponse
    {
        public Guid FileUploadId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
