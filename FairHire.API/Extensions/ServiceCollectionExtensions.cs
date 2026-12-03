using System.Text.Json;
using System.Text.Json.Serialization;
using FairHire.API.Authentication;
using FairHire.API.Configuration;
using FairHire.Application;
using FairHire.Application.DTOs.Authentication;
using FairHire.Infrastructure;
using Microsoft.OpenApi.Models;

namespace FairHire.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddFairHireJwt(configuration, environment);
        services.AddAuthorizationPolicies();
        services.AddFairHireRateLimiting();
        services.AddFairHireCors(configuration);

        var authenticationOptions = configuration
            .GetSection(AuthenticationOptions.SectionName)
            .Get<AuthenticationOptions>() ?? new AuthenticationOptions();
        authenticationOptions.EnsureValid();
        services.AddSingleton(authenticationOptions);

        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

        services.AddProblemDetails();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(SwaggerConfiguration.Configure);
        services.AddHealthChecks();
        services.AddHttpContextAccessor();

        return services;
    }
}
