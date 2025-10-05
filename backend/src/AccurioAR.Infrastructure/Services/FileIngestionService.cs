using System.Data;
using System.Globalization;
using AccurioAR.Core.Interfaces;
using AccurioAR.Core.Models;
using AccurioAR.Infrastructure.Data;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AccurioAR.Infrastructure.Services;

/// <summary>
/// File ingestion service with SqlBulkCopy for high-performance bulk inserts.
/// Performance target: 50K records in < 1 minute, 500K in < 3 minutes.
/// </summary>
public class FileIngestionService : IFileIngestionService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileIngestionService> _logger;
    private readonly BlobServiceClient _blobServiceClient;
    private readonly QueueClient _queueClient;

    public FileIngestionService(
        AppDbContext context,
        IConfiguration configuration,
        ILogger<FileIngestionService> logger,
        BlobServiceClient blobServiceClient,
        QueueClient queueClient)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _blobServiceClient = blobServiceClient;
        _queueClient = queueClient;
    }

    public async Task<Guid> UploadFileAsync(Stream fileStream, string fileName, Guid tenantId, Guid userId)
    {
        var fileUploadId = Guid.NewGuid();

        try
        {
            // 1. Upload to Azure Blob Storage
            var containerClient = _blobServiceClient.GetBlobContainerClient("uploads");
            await containerClient.CreateIfNotExistsAsync();

            var blobName = $"{tenantId}/{fileUploadId}/{fileName}";
            var blobClient = containerClient.GetBlobClient(blobName);

            await blobClient.UploadAsync(fileStream, overwrite: true);
            var blobUri = blobClient.Uri.ToString();

            // 2. Create FileUpload record
            var fileUpload = new FileUpload
            {
                Id = fileUploadId,
                TenantId = tenantId,
                FileName = fileName,
                BlobUri = blobUri,
                UploadedBy = userId,
                UploadedAt = DateTime.UtcNow,
                Status = "Pending",
                Tenant = (await _context.Tenants.FindAsync(tenantId))!,
                UploadedByUser = (await _context.Users.FindAsync(userId))!
            };

            await _context.FileUploads.AddAsync(fileUpload);
            await _context.SaveChangesAsync();

            // 3. Enqueue processing message
            var message = System.Text.Json.JsonSerializer.Serialize(new
            {
                FileUploadId = fileUploadId,
                TenantId = tenantId,
                BlobUri = blobUri
            });
            await _queueClient.SendMessageAsync(message);

            _logger.LogInformation("File uploaded: {FileUploadId}, Tenant: {TenantId}", fileUploadId, tenantId);

            return fileUploadId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file: {FileName}", fileName);
            throw;
        }
    }

    public async Task ProcessFileAsync(Guid fileUploadId)
    {
        var fileUpload = await _context.FileUploads.FindAsync(fileUploadId);
        if (fileUpload == null)
        {
            _logger.LogError("FileUpload not found: {FileUploadId}", fileUploadId);
            return;
        }

        try
        {
            fileUpload.Status = "Processing";
            await _context.SaveChangesAsync();

            // Download blob
            var containerClient = _blobServiceClient.GetBlobContainerClient("uploads");
            var blobClient = containerClient.GetBlobClient(fileUpload.BlobUri.Replace(containerClient.Uri.ToString() + "/", ""));

            using var stream = new MemoryStream();
            await blobClient.DownloadToAsync(stream);
            stream.Position = 0;

            // Parse CSV and convert to DataTable
            var dataTable = ParseCsvToDataTable(stream, fileUpload.TenantId);

            // Bulk insert using SqlBulkCopy
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            var recordsInserted = await BulkInsertAsync(dataTable, connectionString!);

            // Update FileUpload status
            fileUpload.Status = "Completed";
            fileUpload.TotalRecords = dataTable.Rows.Count;
            fileUpload.SuccessfulRecords = recordsInserted;
            fileUpload.FailedRecords = dataTable.Rows.Count - recordsInserted;
            fileUpload.ProcessedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("File processed: {FileUploadId}, Records: {RecordsInserted}", fileUploadId, recordsInserted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing file: {FileUploadId}", fileUploadId);

            fileUpload.Status = "Failed";
            fileUpload.ErrorDetails = ex.Message;
            fileUpload.ProcessedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<FileUploadStatus> GetFileUploadStatusAsync(Guid fileUploadId)
    {
        var fileUpload = await _context.FileUploads.FindAsync(fileUploadId);
        if (fileUpload == null)
        {
            throw new InvalidOperationException($"FileUpload not found: {fileUploadId}");
        }

        return new FileUploadStatus
        {
            Id = fileUpload.Id,
            FileName = fileUpload.FileName,
            Status = fileUpload.Status,
            TotalRecords = fileUpload.TotalRecords,
            SuccessfulRecords = fileUpload.SuccessfulRecords,
            FailedRecords = fileUpload.FailedRecords,
            UploadedAt = fileUpload.UploadedAt,
            ProcessedAt = fileUpload.ProcessedAt,
            ErrorDetails = fileUpload.ErrorDetails
        };
    }

    private DataTable ParseCsvToDataTable(Stream stream, Guid tenantId)
    {
        var dataTable = new DataTable();

        // Add columns matching ClaimLineTask schema
        dataTable.Columns.Add("Id", typeof(Guid));
        dataTable.Columns.Add("TenantId", typeof(Guid));
        dataTable.Columns.Add("ClaimStatus", typeof(string));
        dataTable.Columns.Add("Priority", typeof(string));
        dataTable.Columns.Add("Escalated", typeof(bool));
        dataTable.Columns.Add("CreatedAt", typeof(DateTime));
        dataTable.Columns.Add("UpdatedAt", typeof(DateTime));
        dataTable.Columns.Add("InvoiceNumber", typeof(string));
        dataTable.Columns.Add("InvoiceDate", typeof(DateTime));
        dataTable.Columns.Add("InvoiceAge", typeof(int));
        dataTable.Columns.Add("AccountNumber", typeof(string));
        dataTable.Columns.Add("CustomerId", typeof(string));
        dataTable.Columns.Add("CustomerName", typeof(string));
        dataTable.Columns.Add("DateOfBirth", typeof(DateTime));
        dataTable.Columns.Add("PayorCode", typeof(string));
        dataTable.Columns.Add("PayorGroup", typeof(string));
        dataTable.Columns.Add("InvoiceStatus", typeof(string));
        dataTable.Columns.Add("BalanceDue", typeof(decimal));
        dataTable.Columns.Add("ListPrice", typeof(decimal));
        dataTable.Columns.Add("DosAge", typeof(int));
        // ... (add remaining columns as needed)

        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null
        });

        csv.Read();
        csv.ReadHeader();

        while (csv.Read())
        {
            var row = dataTable.NewRow();

            row["Id"] = Guid.NewGuid();
            row["TenantId"] = tenantId;
            row["ClaimStatus"] = "Pending";
            row["Priority"] = "Normal";
            row["Escalated"] = false;
            row["CreatedAt"] = DateTime.UtcNow;
            row["UpdatedAt"] = DateTime.UtcNow;

            // Map CSV columns to database columns
            row["InvoiceNumber"] = csv.GetField<string>("Invoice.Number");
            row["InvoiceDate"] = ParseDate(csv.GetField<string>("Invoice.Date"));
            row["InvoiceAge"] = 0; // Will be computed
            row["AccountNumber"] = csv.GetField<string>("Account.Number");
            row["CustomerId"] = csv.GetField<string>("Customer.ID");
            row["CustomerName"] = csv.GetField<string>("Customer.Name");
            row["DateOfBirth"] = ParseDate(csv.GetField<string>("DOB"));
            row["PayorCode"] = csv.GetField<string>("Payor.Code");
            row["PayorGroup"] = csv.GetField<string>("Payor.Group");
            row["InvoiceStatus"] = csv.GetField<string>("Invoice.Status");
            row["BalanceDue"] = ParseDecimal(csv.GetField<string>("Balance.Due"));
            row["ListPrice"] = ParseDecimal(csv.GetField<string>("List.Price"));
            row["DosAge"] = 0;

            dataTable.Rows.Add(row);
        }

        return dataTable;
    }

    private async Task<int> BulkInsertAsync(DataTable dataTable, string connectionString)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.TableLock, null)
        {
            DestinationTableName = "ClaimLineTasks",
            BatchSize = 10000,
            BulkCopyTimeout = 600
        };

        // Map columns
        bulkCopy.ColumnMappings.Add("Id", "Id");
        bulkCopy.ColumnMappings.Add("TenantId", "TenantId");
        bulkCopy.ColumnMappings.Add("ClaimStatus", "ClaimStatus");
        bulkCopy.ColumnMappings.Add("Priority", "Priority");
        bulkCopy.ColumnMappings.Add("Escalated", "Escalated");
        bulkCopy.ColumnMappings.Add("CreatedAt", "CreatedAt");
        bulkCopy.ColumnMappings.Add("UpdatedAt", "UpdatedAt");
        bulkCopy.ColumnMappings.Add("InvoiceNumber", "InvoiceNumber");
        bulkCopy.ColumnMappings.Add("InvoiceDate", "InvoiceDate");
        bulkCopy.ColumnMappings.Add("InvoiceAge", "InvoiceAge");
        bulkCopy.ColumnMappings.Add("AccountNumber", "AccountNumber");
        bulkCopy.ColumnMappings.Add("CustomerId", "CustomerId");
        bulkCopy.ColumnMappings.Add("CustomerName", "CustomerName");
        bulkCopy.ColumnMappings.Add("DateOfBirth", "DateOfBirth");
        bulkCopy.ColumnMappings.Add("PayorCode", "PayorCode");
        bulkCopy.ColumnMappings.Add("PayorGroup", "PayorGroup");
        bulkCopy.ColumnMappings.Add("InvoiceStatus", "InvoiceStatus");
        bulkCopy.ColumnMappings.Add("BalanceDue", "BalanceDue");
        bulkCopy.ColumnMappings.Add("ListPrice", "ListPrice");
        bulkCopy.ColumnMappings.Add("DosAge", "DosAge");
        // ... (add remaining column mappings)

        await bulkCopy.WriteToServerAsync(dataTable);

        return dataTable.Rows.Count;
    }

    private DateTime? ParseDate(string? dateString)
    {
        if (string.IsNullOrWhiteSpace(dateString))
            return null;

        if (DateTime.TryParse(dateString, out var result))
            return result;

        return null;
    }

    private decimal? ParseDecimal(string? decimalString)
    {
        if (string.IsNullOrWhiteSpace(decimalString))
            return null;

        if (decimal.TryParse(decimalString, out var result))
            return result;

        return null;
    }
}
