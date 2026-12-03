using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Geekhub.Backend.Infrastructure.DatabaseAdapter;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DatabaseAdapterOptions__ConnectionString")
            ?? "Host=localhost;Port=5432;Database=geekhub_db;Username=admin;Password=m7Tu2lwq4a7asdht93ARpa";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
