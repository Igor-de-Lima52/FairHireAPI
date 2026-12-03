using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FairHire.Infrastructure.Data;

public sealed class FairHireDbContextFactory : IDesignTimeDbContextFactory<FairHireDbContext>
{
    public FairHireDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=FairHireDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<FairHireDbContext>()
            .UseSqlServer(connectionString, sqlServer =>
                sqlServer.MigrationsAssembly(typeof(FairHireDbContext).Assembly.FullName))
            .Options;

        return new FairHireDbContext(options);
    }
}
