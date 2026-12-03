using FairHire.Application.Common;
using Microsoft.AspNetCore.Authorization;

namespace FairHire.API.Authentication;

public static class AuthorizationConfiguration
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AppPolicies.BlindScreeningRead, policy =>
                policy.RequireRole(AppRoles.Recruiter, AppRoles.HRManager, AppRoles.Admin));

            options.AddPolicy(AppPolicies.BlindScreeningEvaluate, policy =>
                policy.RequireRole(AppRoles.Recruiter, AppRoles.HRManager, AppRoles.Admin));

            options.AddPolicy(AppPolicies.SelectionPipeline, policy =>
                policy.RequireRole(AppRoles.Recruiter, AppRoles.HRManager, AppRoles.Admin));

            options.AddPolicy(AppPolicies.PipelineMetrics, policy =>
                policy.RequireRole(AppRoles.Recruiter, AppRoles.HRManager, AppRoles.Auditor, AppRoles.Admin));

            options.AddPolicy(AppPolicies.DiversityAnalytics, policy =>
                policy.RequireRole(AppRoles.HRManager, AppRoles.Auditor, AppRoles.Admin));

            options.AddPolicy(AppPolicies.FairnessAuditWrite, policy =>
                policy.RequireRole(AppRoles.HRManager, AppRoles.Admin));

            options.AddPolicy(AppPolicies.FairnessAuditRead, policy =>
                policy.RequireRole(AppRoles.HRManager, AppRoles.Auditor, AppRoles.Admin));

            options.AddPolicy(AppPolicies.AuditLogsRead, policy =>
                policy.RequireRole(AppRoles.Auditor, AppRoles.Admin));

            options.AddPolicy(AppPolicies.UserManagement, policy =>
                policy.RequireRole(AppRoles.Admin));
        });

        return services;
    }
}
