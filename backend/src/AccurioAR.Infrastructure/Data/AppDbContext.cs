using Microsoft.EntityFrameworkCore;
using AccurioAR.Core.Models;

namespace AccurioAR.Infrastructure.Data;

public class AppDbContext : DbContext
{
    private readonly Guid? _currentTenantId;
    public bool DisableAuditLogging { get; set; } = false;

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options, Guid? currentTenantId) : base(options)
    {
        _currentTenantId = currentTenantId;
    }

    // DbSets for all 8 entities
    public DbSet<ClaimLineTask> ClaimLineTasks => Set<ClaimLineTask>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<UserTenant> UserTenants => Set<UserTenant>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<AssignmentRule> AssignmentRules => Set<AssignmentRule>();
    public DbSet<FileUpload> FileUploads => Set<FileUpload>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ===== COMPOSITE PRIMARY KEYS =====

        modelBuilder.Entity<UserTenant>()
            .HasKey(ut => new { ut.UserId, ut.TenantId });

        // ===== GLOBAL QUERY FILTERS (Multi-Tenancy) =====

        if (_currentTenantId.HasValue)
        {
            modelBuilder.Entity<ClaimLineTask>().HasQueryFilter(e => e.TenantId == _currentTenantId.Value);
            modelBuilder.Entity<ActivityLog>().HasQueryFilter(e => e.TenantId == _currentTenantId.Value);
            modelBuilder.Entity<FileUpload>().HasQueryFilter(e => e.TenantId == _currentTenantId.Value);
            modelBuilder.Entity<AssignmentRule>().HasQueryFilter(e => e.TenantId == _currentTenantId.Value);
        }

        // ===== INDEXES FOR CLAIMLINETASK (8 composite indexes) =====

        // 1. Most common query: My Tasks filtered by status and assigned user
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.TenantId, c.ClaimStatus, c.AssignedTo, c.InvoiceDate })
            .HasDatabaseName("IX_ClaimLineTask_TenantId_Status_AssignedTo_InvoiceDate");

        // 2. Priority-based queries
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.TenantId, c.Priority, c.ClaimStatus })
            .HasDatabaseName("IX_ClaimLineTask_TenantId_Priority_ClaimStatus");

        // 3. Payor-based filtering
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.TenantId, c.PayorCode, c.InvoiceStatus })
            .HasDatabaseName("IX_ClaimLineTask_TenantId_PayorCode_InvoiceStatus");

        // 4. Escalation queries
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.TenantId, c.Escalated, c.EscalatedAt })
            .HasDatabaseName("IX_ClaimLineTask_TenantId_Escalated_EscalatedAt")
            .HasFilter("[Escalated] = 1");

        // 5. Invoice number lookup (UNIQUE)
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.InvoiceNumber, c.TenantId })
            .IsUnique()
            .HasDatabaseName("IX_ClaimLineTask_InvoiceNumber_TenantId");

        // 6. Account number lookup
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => new { c.AccountNumber, c.TenantId })
            .HasDatabaseName("IX_ClaimLineTask_AccountNumber_TenantId");

        // 7. Hot/Cold data separation (for archival queries)
        modelBuilder.Entity<ClaimLineTask>()
            .HasIndex(c => c.LastWorkedDate)
            .HasDatabaseName("IX_ClaimLineTask_LastWorkedDate");

        // 8. Activity log queries (for audit trail)
        modelBuilder.Entity<ActivityLog>()
            .HasIndex(a => new { a.TenantId, a.EntityId, a.Timestamp })
            .HasDatabaseName("IX_ActivityLog_TenantId_EntityId_Timestamp");

        // ===== ADDITIONAL INDEXES =====

        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.Subdomain)
            .IsUnique()
            .HasDatabaseName("IX_Tenant_Subdomain");

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("IX_User_Email");

        // ===== RELATIONSHIPS =====

        // User <-> UserTenant <-> Tenant (many-to-many)
        modelBuilder.Entity<UserTenant>()
            .HasOne(ut => ut.User)
            .WithMany(u => u.UserTenants)
            .HasForeignKey(ut => ut.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserTenant>()
            .HasOne(ut => ut.Tenant)
            .WithMany(t => t.UserTenants)
            .HasForeignKey(ut => ut.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // ClaimLineTask -> Tenant (many-to-one)
        modelBuilder.Entity<ClaimLineTask>()
            .HasOne(c => c.Tenant)
            .WithMany(t => t.ClaimLineTasks)
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // ClaimLineTask -> User (AssignedTo) (many-to-one, optional)
        modelBuilder.Entity<ClaimLineTask>()
            .HasOne(c => c.AssignedUser)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(c => c.AssignedTo)
            .OnDelete(DeleteBehavior.SetNull);

        // TimeEntry -> ClaimLineTask (many-to-one)
        modelBuilder.Entity<TimeEntry>()
            .HasOne(te => te.ClaimLineTask)
            .WithMany(c => c.TimeEntries)
            .HasForeignKey(te => te.ClaimLineTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // TimeEntry -> User (many-to-one)
        modelBuilder.Entity<TimeEntry>()
            .HasOne(te => te.User)
            .WithMany(u => u.TimeEntries)
            .HasForeignKey(te => te.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ActivityLog -> User (many-to-one)
        modelBuilder.Entity<ActivityLog>()
            .HasOne(al => al.User)
            .WithMany(u => u.ActivityLogs)
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // AssignmentRule -> Tenant (many-to-one)
        modelBuilder.Entity<AssignmentRule>()
            .HasOne(ar => ar.Tenant)
            .WithMany(t => t.AssignmentRules)
            .HasForeignKey(ar => ar.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // FileUpload -> Tenant (many-to-one)
        modelBuilder.Entity<FileUpload>()
            .HasOne(fu => fu.Tenant)
            .WithMany(t => t.FileUploads)
            .HasForeignKey(fu => fu.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // FileUpload -> User (UploadedBy) (many-to-one)
        modelBuilder.Entity<FileUpload>()
            .HasOne(fu => fu.UploadedByUser)
            .WithMany()
            .HasForeignKey(fu => fu.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // ===== DATA SEEDING (for development only) =====
        // Note: T030 will add proper seed data
        // This is just to ensure database creates successfully

        // ===== IMPORTANT: TABLE PARTITIONING =====
        // Table partitioning for ClaimLineTask will be added in migration (T027)
        // Cannot be done in OnModelCreating - requires raw SQL in migration
        // See data-model-revised.md for SQL script
    }

    // ===== AUDIT LOG INTERCEPTOR (SaveChanges Override) =====
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Skip audit logging if disabled (eg during seeding)
        if (DisableAuditLogging)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }

        // Capture changes before saving
        var auditEntries = new List<ActivityLog>();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is ActivityLog || entry.State == EntityState.Unchanged)
                continue;

            var auditEntry = new ActivityLog
            {
                Id = Guid.NewGuid(),
                TenantId = _currentTenantId ?? Guid.Empty,
                EntityType = entry.Entity.GetType().Name,
                EntityId = GetEntityId(entry.Entity),
                Action = entry.State.ToString(),
                UserId = Guid.Empty, // TODO: Get from current user context (T040)
                Timestamp = DateTime.UtcNow,
                OldValues = entry.State == EntityState.Modified ? SerializeProperties(entry.OriginalValues) : null,
                NewValues = entry.State == EntityState.Added || entry.State == EntityState.Modified
                    ? SerializeProperties(entry.CurrentValues) : null,
                IPAddress = "0.0.0.0", // TODO: Get from HttpContext (T040)
                UserAgent = "Unknown" // TODO: Get from HttpContext (T040)
            };

            auditEntries.Add(auditEntry);
        }

        // Save main changes
        var result = await base.SaveChangesAsync(cancellationToken);

        // Save audit entries
        if (auditEntries.Any())
        {
            await ActivityLogs.AddRangeAsync(auditEntries, cancellationToken);
            await base.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private Guid GetEntityId(object entity)
    {
        var prop = entity.GetType().GetProperty("Id");
        if (prop != null && prop.PropertyType == typeof(Guid))
        {
            return (Guid)prop.GetValue(entity)!;
        }
        return Guid.Empty;
    }

    private string? SerializeProperties(Microsoft.EntityFrameworkCore.ChangeTracking.PropertyValues? propertyValues)
    {
        if (propertyValues == null) return null;

        // Extract only scalar properties (exclude navigation properties)
        var properties = propertyValues.Properties
            .Where(p => !p.IsForeignKey() && !p.IsKey() || p.IsPrimaryKey())
            .ToDictionary(
                p => p.Name,
                p => propertyValues[p]
            );

        return System.Text.Json.JsonSerializer.Serialize(properties);
    }
}
