using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using FairHire.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FairHire.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{DatabaseOptions.ConnectionStringName}' is not configured.");
        }

        var databaseOptions = new DatabaseOptions
        {
            ConnectionString = connectionString
        };

        services.AddSingleton(databaseOptions);

        services.AddDbContext<FairHireDbContext>((serviceProvider, options) =>
        {
            var optionsValue = serviceProvider.GetRequiredService<DatabaseOptions>();

            options.UseSqlServer(optionsValue.ConnectionString, sqlServer =>
            {
                sqlServer.MigrationsAssembly(typeof(FairHireDbContext).Assembly.FullName);
                sqlServer.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
                sqlServer.CommandTimeout(60);
            });
        });

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = false;
            options.SignIn.RequireConfirmedEmail = false;

            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredUniqueChars = 4;

            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddRoles<ApplicationRole>()
        .AddEntityFrameworkStores<FairHireDbContext>();

        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();

        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<ICandidateProfileRepository, CandidateProfileRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IBlindProfileRepository, BlindProfileRepository>();
        services.AddScoped<IPipelineEventRepository, PipelineEventRepository>();
        services.AddScoped<ICandidateEvaluationRepository, CandidateEvaluationRepository>();
        services.AddScoped<IDiversitySurveyRepository, DiversitySurveyRepository>();
        services.AddScoped<IJobSelectionCriterionRepository, JobSelectionCriterionRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
