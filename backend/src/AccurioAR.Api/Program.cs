using AccurioAR.Api.BackgroundServices;
using AccurioAR.Api.Middleware;
using AccurioAR.Api.SignalR;
using AccurioAR.Core.Interfaces;
using AccurioAR.Infrastructure.Data;
using AccurioAR.Infrastructure.Repositories;
using AccurioAR.Infrastructure.Services;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Database context (using SQLite for local development)
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=accurioar.db";
    options.UseSqlite(connectionString);
});

// Azure services (optional for MVP - will use in-memory fallbacks)
if (!string.IsNullOrEmpty(builder.Configuration.GetConnectionString("AzureStorageConnectionString")))
{
    var storageConnectionString = builder.Configuration.GetConnectionString("AzureStorageConnectionString");
    builder.Services.AddSingleton(x => new BlobServiceClient(storageConnectionString));
    builder.Services.AddSingleton(x => new QueueClient(storageConnectionString, "file-processing"));
}
else
{
    // Mock services for local development
    builder.Services.AddSingleton(x => new BlobServiceClient("UseDevelopmentStorage=true"));
    builder.Services.AddSingleton(x => new QueueClient("UseDevelopmentStorage=true", "file-processing"));
}

// Register repositories
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IClaimLineTaskRepository, ClaimLineTaskRepository>();

// Register services
builder.Services.AddScoped<IFileIngestionService, FileIngestionService>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();

// SignalR
builder.Services.AddSignalR();

// Background services
// builder.Services.AddHostedService<FileProcessingBackgroundService>(); // Uncomment when Azure Storage is configured

// HttpContextAccessor for middleware
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS
app.UseCors("AllowFrontend");

// Custom middleware
app.UseAuditLogging();
// app.UseTenantResolution(); // Enable when multi-tenancy is needed

app.UseAuthorization();

app.MapControllers();
app.MapHub<DashboardHub>("/hubs/dashboard");

// Seed database on startup (development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    try
    {
        await SeedData.InitializeAsync(services);
        app.Logger.LogInformation("Database seeded successfully");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred seeding the database");
    }
}

app.Run();
