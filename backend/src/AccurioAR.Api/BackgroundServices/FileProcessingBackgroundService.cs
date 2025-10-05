using System.Text.Json;
using AccurioAR.Core.Interfaces;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

namespace AccurioAR.Api.BackgroundServices;

/// <summary>
/// Background service that processes file uploads asynchronously.
/// Dequeues messages from Azure Storage Queue and calls FileIngestionService.
/// </summary>
public class FileProcessingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FileProcessingBackgroundService> _logger;
    private readonly QueueClient _queueClient;

    public FileProcessingBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<FileProcessingBackgroundService> logger,
        QueueClient queueClient)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _queueClient = queueClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("FileProcessingBackgroundService started");

        // Ensure queue exists
        await _queueClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Dequeue messages (up to 10 at a time)
                QueueMessage[] messages = await _queueClient.ReceiveMessagesAsync(
                    maxMessages: 10,
                    visibilityTimeout: TimeSpan.FromMinutes(10),
                    cancellationToken: stoppingToken);

                if (messages.Length == 0)
                {
                    // No messages, wait before polling again
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }

                // Process each message
                foreach (var message in messages)
                {
                    try
                    {
                        await ProcessMessageAsync(message, stoppingToken);

                        // Delete message after successful processing
                        await _queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt, stoppingToken);

                        _logger.LogInformation("Message processed and deleted: {MessageId}", message.MessageId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message: {MessageId}", message.MessageId);

                        // Message will become visible again after visibility timeout
                        // Implement dead-letter queue logic here if needed
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in FileProcessingBackgroundService");
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        _logger.LogInformation("FileProcessingBackgroundService stopped");
    }

    private async Task ProcessMessageAsync(QueueMessage message, CancellationToken cancellationToken)
    {
        // Deserialize message
        var messageData = JsonSerializer.Deserialize<FileUploadMessage>(message.MessageText);
        if (messageData == null)
        {
            _logger.LogWarning("Invalid message format: {MessageText}", message.MessageText);
            return;
        }

        _logger.LogInformation(
            "Processing file upload: FileUploadId={FileUploadId}, TenantId={TenantId}",
            messageData.FileUploadId, messageData.TenantId);

        // Create a scope to resolve scoped services
        using var scope = _serviceProvider.CreateScope();
        var fileIngestionService = scope.ServiceProvider.GetRequiredService<IFileIngestionService>();

        // Process the file
        await fileIngestionService.ProcessFileAsync(messageData.FileUploadId);

        _logger.LogInformation("File processing completed: FileUploadId={FileUploadId}", messageData.FileUploadId);

        // TODO: Send SignalR notification to user (T042)
        // var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<DashboardHub>>();
        // await hubContext.Clients.Group($"tenant-{messageData.TenantId}").SendAsync("FileProcessingComplete", messageData.FileUploadId);
    }

    private class FileUploadMessage
    {
        public Guid FileUploadId { get; set; }
        public Guid TenantId { get; set; }
        public string BlobUri { get; set; } = string.Empty;
    }
}
