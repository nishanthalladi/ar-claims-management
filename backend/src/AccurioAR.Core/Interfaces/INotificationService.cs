namespace AccurioAR.Core.Interfaces;

/// <summary>
/// Service interface for sending notifications (email, SMS, etc.).
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Sends a generic email notification.
    /// </summary>
    Task SendEmailAsync(string to, string subject, string body);

    /// <summary>
    /// Sends escalation notification to manager.
    /// </summary>
    Task SendEscalationNotificationAsync(Guid taskId, Guid managerId, string justification);

    /// <summary>
    /// Sends file processing completion notification to uploader.
    /// </summary>
    Task SendFileProcessingCompleteAsync(Guid uploadId, Guid userId, int totalRecords, int successfulRecords);

    /// <summary>
    /// Sends file processing failure notification to uploader.
    /// </summary>
    Task SendFileProcessingFailedAsync(Guid uploadId, Guid userId, string errorMessage);
}
