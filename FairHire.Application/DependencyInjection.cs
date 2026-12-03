using FairHire.Application.Interfaces.Services;
using FairHire.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FairHire.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IBlindScreeningService, BlindScreeningService>();
        services.AddScoped<ISelectionPipelineService, SelectionPipelineService>();
        services.AddScoped<IDiversityAnalyticsService, DiversityAnalyticsService>();
        services.AddScoped<IFairnessAuditService, FairnessAuditService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserManagementService, UserManagementService>();

        return services;
    }
}
