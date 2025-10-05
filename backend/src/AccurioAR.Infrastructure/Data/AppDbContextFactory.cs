using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AccurioAR.Infrastructure.Data;

/// <summary>
/// Design-time factory for creating AppDbContext instances during EF Core migrations.
/// This is required because AppDbContext has multiple constructors.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        // Use SQLite for design-time (migrations generation) on macOS
        // The actual connection string will be injected at runtime
        optionsBuilder.UseSqlite("Data Source=accurioar.db");

        return new AppDbContext(optionsBuilder.Options);
    }
}
