namespace AccurioAR.Core.Interfaces;

/// <summary>
/// Service interface for handling file uploads and CSV processing.
/// Critical for scale: must handle 50K records in < 1 minute, 500K in < 3 minutes.
/// </summary>
public interface IFileIngestionService
{
    /// <summary>
    /// Uploads a file to Azure Blob Storage and enqueues for processing.
    /// </summary>
    /// <param name="fileStream">The file stream to upload</param>
    /// <param name="fileName">Original file name</param>
    /// <param name="tenantId">Tenant ID</param>
    /// <param name="userId">User who uploaded the file</param>
    /// <returns>File upload ID</returns>
    Task<Guid> UploadFileAsync(Stream fileStream, string fileName, Guid tenantId, Guid userId);

    /// <summary>
    /// Processes a CSV file and inserts records using SqlBulkCopy.
    /// Called by background worker.
    /// </summary>
    /// <param name="fileUploadId">File upload ID</param>
    Task ProcessFileAsync(Guid fileUploadId);

    /// <summary>
    /// Gets the status of a file upload.
    /// </summary>
    Task<FileUploadStatus> GetFileUploadStatusAsync(Guid fileUploadId);
}

/// <summary>
/// File upload status DTO.
/// </summary>
public class FileUploadStatus
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? TotalRecords { get; set; }
    public int? SuccessfulRecords { get; set; }
    public int? FailedRecords { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ErrorDetails { get; set; }
}
