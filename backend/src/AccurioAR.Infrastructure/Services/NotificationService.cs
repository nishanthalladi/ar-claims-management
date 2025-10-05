using AccurioAR.Core.Interfaces;
using AccurioAR.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AccurioAR.Infrastructure.Services;

/// <summary>
/// Notification service for sending emails and other notifications.
/// MVP implementation logs to console. Can be extended with SendGrid/SMTP.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext context, ILogger<NotificationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // MVP: Log to console
        // TODO: Integrate with Azure SendGrid or SMTP
        _logger.LogInformation(
            "Email sent to {To}: Subject={Subject}, Body={Body}",
            to, subject, body);

        await Task.CompletedTask;
    }

    public async Task SendEscalationNotificationAsync(Guid taskId, Guid managerId, string justification)
    {
        var task = await _context.ClaimLineTasks.FindAsync(taskId);
        var manager = await _context.Users.FindAsync(managerId);

        if (task == null || manager == null)
        {
            _logger.LogWarning("Task or Manager not found for escalation notification");
            return;
        }

        var subject = $"Task Escalated: {task.InvoiceNumber}";
        var body = $@"
A task has been escalated and requires your attention.

Task ID: {task.Id}
Invoice Number: {task.InvoiceNumber}
Customer: {task.CustomerName}
Balance Due: ${task.BalanceDue:F2}
Escalation Justification: {justification}

Please review this task in the Accurio AR system.
";

        await SendEmailAsync(manager.Email, subject, body);

        _logger.LogInformation(
            "Escalation notification sent for task {TaskId} to manager {ManagerId}",
            taskId, managerId);
    }

    public async Task SendFileProcessingCompleteAsync(Guid uploadId, Guid userId, int totalRecords, int successfulRecords)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            _logger.LogWarning("User not found for file processing notification");
            return;
        }

        var subject = "File Processing Complete";
        var body = $@"
Your file upload has been processed successfully.

Upload ID: {uploadId}
Total Records: {totalRecords}
Successful: {successfulRecords}
Failed: {totalRecords - successfulRecords}

You can view the results in the Accurio AR system.
";

        await SendEmailAsync(user.Email, subject, body);

        _logger.LogInformation(
            "File processing complete notification sent for upload {UploadId} to user {UserId}",
            uploadId, userId);
    }

    public async Task SendFileProcessingFailedAsync(Guid uploadId, Guid userId, string errorMessage)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            _logger.LogWarning("User not found for file processing failure notification");
            return;
        }

        var subject = "File Processing Failed";
        var body = $@"
Your file upload failed to process.

Upload ID: {uploadId}
Error: {errorMessage}

Please check the file format and try again, or contact support for assistance.
";

        await SendEmailAsync(user.Email, subject, body);

        _logger.LogError(
            "File processing failed notification sent for upload {UploadId} to user {UserId}: {Error}",
            uploadId, userId, errorMessage);
    }
}
