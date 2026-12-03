using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FairHire.Tests.Infrastructure;

public sealed class MigrationTests
{
    [Fact]
    public void Migrations_DiscoverIdentityAndRefreshTokenMigration()
    {
        using var context = CreateContext();

        var migrations = context.Database.GetMigrations().ToArray();

        Assert.Contains(
            migrations,
            migration => migration.EndsWith("_AddIdentityAndRefreshTokens", StringComparison.Ordinal));
        Assert.Contains(
            migrations,
            migration => migration.EndsWith("_InitialCreate", StringComparison.Ordinal));
    }

    [Fact]
    public void ModelSnapshot_ContainsIdentityAndRefreshTokenEntities()
    {
        using var context = CreateContext();
        var migrationAssembly = context.GetService<IMigrationsAssembly>();
        var snapshot = migrationAssembly.ModelSnapshot;

        Assert.NotNull(snapshot);
        var entityNames = snapshot!.Model.GetEntityTypes().Select(entity => entity.Name).ToArray();
        Assert.Contains(typeof(ApplicationUser).FullName, entityNames);
        Assert.Contains(typeof(ApplicationRole).FullName, entityNames);
        Assert.Contains(typeof(RefreshToken).FullName, entityNames);
    }

    private static FairHireDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<FairHireDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;Database=FairHireMigrationTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;

        return new FairHireDbContext(options);
    }
}
