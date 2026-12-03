using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FairHire.Application.Common;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace FairHire.Tests.Integration;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "FairHire";
    public const string Audience = "FairHire.Client";
    public const string SecretKey = "integration-test-secret-key-with-at-least-32-bytes";
    public const string AuditorEmail = "auditor@fairhire.test";
    public const string AuditorPassword = "FairHire!Test123";
    public const string AdminEmail = "admin@fairhire.test";
    public const string AdminPassword = "FairHire!Admin123";

    private readonly string _databaseName = $"FairHireTests-{Guid.NewGuid()}";

    public ApiWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Issuer", Issuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", Audience);
        Environment.SetEnvironmentVariable("Jwt__SecretKey", SecretKey);
        Environment.SetEnvironmentVariable("Jwt__ExpirationMinutes", "15");
        Environment.SetEnvironmentVariable("Authentication__RefreshTokenLifetimeDays", "7");
        Environment.SetEnvironmentVariable("Database__SeedOnStartup", "false");
    }

    public Guid AuditorUserId { get; private set; }

    public Guid AdminUserId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:SecretKey"] = SecretKey,
                ["Jwt:ExpirationMinutes"] = "15",
                ["Authentication:RefreshTokenLifetimeDays"] = "7",
                ["Database:SeedOnStartup"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<FairHireDbContext>>();
            services.AddDbContext<FairHireDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();

        return host;
    }

    public HttpClient CreateHttpsClient()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public static string CreateToken(Guid userId, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task SeedAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<FairHireDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName));
            }
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        AuditorUserId = await EnsureUserAsync(
            userManager,
            AuditorEmail,
            "Test Auditor",
            AuditorPassword,
            AppRoles.Auditor);

        AdminUserId = await EnsureUserAsync(
            userManager,
            AdminEmail,
            "Test Admin",
            AdminPassword,
            AppRoles.Admin);
    }

    private static async Task<Guid> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser(email, displayName);
            var createResult = await userManager.CreateAsync(user, password);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(" ", createResult.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(" ", roleResult.Errors.Select(error => error.Description)));
            }
        }

        return user.Id;
    }
}
