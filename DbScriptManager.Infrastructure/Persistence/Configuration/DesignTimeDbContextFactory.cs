using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DbScriptManager.Infrastructure.Persistence.Configuration;

/// <summary>
/// Used only by "dotnet ef" to build the model for migrations; never at runtime.
/// Applying migrations passes a real connection string with --connection.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDBContext>
{
    private const string LocalDbConnection =
        @"Server=(localdb)\MSSQLLocalDB;Database=DbScriptManager;Trusted_Connection=True;TrustServerCertificate=True";

    public ApplicationDBContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ApplicationDBContext>().UseSqlServer(LocalDbConnection).Options);
}
