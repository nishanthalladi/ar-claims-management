using AccurioAR.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AccurioAR.Infrastructure.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Disable audit logging during seeding
        context.DisableAuditLogging = true;

        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Check if data already exists
        if (await context.Tenants.AnyAsync())
        {
            return; // Database already seeded
        }

        // Seed Tenants
        var lincareId = Guid.NewGuid();
        var testHospitalId = Guid.NewGuid();

        var tenants = new[]
        {
            new Tenant
            {
                Id = lincareId,
                Name = "Lincare",
                Subdomain = "lincare",
                LogoUrl = null,
                PrimaryColor = "#0066cc",
                SecondaryColor = "#ffffff",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UserTenants = new List<UserTenant>(),
                ClaimLineTasks = new List<ClaimLineTask>(),
                AssignmentRules = new List<AssignmentRule>(),
                FileUploads = new List<FileUpload>()
            },
            new Tenant
            {
                Id = testHospitalId,
                Name = "Test Hospital",
                Subdomain = "testhospital",
                LogoUrl = null,
                PrimaryColor = "#ff6600",
                SecondaryColor = "#ffffff",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UserTenants = new List<UserTenant>(),
                ClaimLineTasks = new List<ClaimLineTask>(),
                AssignmentRules = new List<AssignmentRule>(),
                FileUploads = new List<FileUpload>()
            }
        };

        await context.Tenants.AddRangeAsync(tenants);
        await context.SaveChangesAsync();

        // Seed Users
        var adminId = Guid.NewGuid();
        var specialistId = Guid.NewGuid();
        var specialist2Id = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var clientId = Guid.NewGuid();

        var users = new[]
        {
            new User
            {
                Id = adminId,
                Email = "admin@accurioar.test",
                FirstName = "Admin",
                LastName = "User",
                PasswordHash = "AQAAAAEAACcQAAAAEDummyHashForDevOnly", // Test123! (should be properly hashed in production)
                MfaEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = null,
                UserTenants = new List<UserTenant>(),
                AssignedTasks = new List<ClaimLineTask>(),
                TimeEntries = new List<TimeEntry>(),
                ActivityLogs = new List<ActivityLog>()
            },
            new User
            {
                Id = specialistId,
                Email = "specialist@accurioar.test",
                FirstName = "AR",
                LastName = "Specialist",
                PasswordHash = "AQAAAAEAACcQAAAAEDummyHashForDevOnly",
                MfaEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = null,
                UserTenants = new List<UserTenant>(),
                AssignedTasks = new List<ClaimLineTask>(),
                TimeEntries = new List<TimeEntry>(),
                ActivityLogs = new List<ActivityLog>()
            },
            new User
            {
                Id = specialist2Id,
                Email = "specialist2@accurioar.test",
                FirstName = "AR",
                LastName = "Specialist2",
                PasswordHash = "AQAAAAEAACcQAAAAEDummyHashForDevOnly",
                MfaEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = null,
                UserTenants = new List<UserTenant>(),
                AssignedTasks = new List<ClaimLineTask>(),
                TimeEntries = new List<TimeEntry>(),
                ActivityLogs = new List<ActivityLog>()
            },
            new User
            {
                Id = managerId,
                Email = "manager@accurioar.test",
                FirstName = "Manager",
                LastName = "User",
                PasswordHash = "AQAAAAEAACcQAAAAEDummyHashForDevOnly",
                MfaEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = null,
                UserTenants = new List<UserTenant>(),
                AssignedTasks = new List<ClaimLineTask>(),
                TimeEntries = new List<TimeEntry>(),
                ActivityLogs = new List<ActivityLog>()
            },
            new User
            {
                Id = clientId,
                Email = "client@lincare.test",
                FirstName = "Client",
                LastName = "User",
                PasswordHash = "AQAAAAEAACcQAAAAEDummyHashForDevOnly",
                MfaEnabled = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = null,
                UserTenants = new List<UserTenant>(),
                AssignedTasks = new List<ClaimLineTask>(),
                TimeEntries = new List<TimeEntry>(),
                ActivityLogs = new List<ActivityLog>()
            }
        };

        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();

        // Seed UserTenant associations
        var userTenants = new[]
        {
            new UserTenant { UserId = adminId, TenantId = lincareId, User = users[0], Tenant = tenants[0] },
            new UserTenant { UserId = adminId, TenantId = testHospitalId, User = users[0], Tenant = tenants[1] },
            new UserTenant { UserId = specialistId, TenantId = lincareId, User = users[1], Tenant = tenants[0] },
            new UserTenant { UserId = specialist2Id, TenantId = lincareId, User = users[2], Tenant = tenants[0] },
            new UserTenant { UserId = managerId, TenantId = lincareId, User = users[3], Tenant = tenants[0] },
            new UserTenant { UserId = clientId, TenantId = lincareId, User = users[4], Tenant = tenants[0] }
        };

        await context.UserTenants.AddRangeAsync(userTenants);
        await context.SaveChangesAsync();

        // Seed Assignment Rule
        var assignmentRule = new AssignmentRule
        {
            Id = Guid.NewGuid(),
            TenantId = lincareId,
            Name = "Lincare Round-Robin",
            Method = "RoundRobin",
            TargetUserIds = $"[\"{specialistId}\",\"{specialist2Id}\"]", // JSON array of user IDs
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Tenant = tenants[0]
        };

        await context.AssignmentRules.AddAsync(assignmentRule);
        await context.SaveChangesAsync();
    }
}
