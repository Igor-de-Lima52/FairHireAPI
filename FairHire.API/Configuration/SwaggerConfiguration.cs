using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace FairHire.API.Configuration;

public static class SwaggerConfiguration
{
    public static void Configure(SwaggerGenOptions options)
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "FairHire API",
            Version = "v1",
            Description =
                "Fair and inclusive recruitment API focused on blind screening, objective evaluation, " +
                "selection-criteria fairness review, consent-based diversity analytics, and auditability. " +
                "Access tokens are HS256 JWTs; refresh tokens rotate and are stored only as SHA-256 hashes. " +
                "Errors use application/problem+json with a traceId and timestamp."
        });

        var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
        }

        options.DescribeAllParametersInCamelCase();
        options.SupportNonNullableReferenceTypes();
        options.OperationFilter<CommonResponsesOperationFilter>();

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste a JWT access token. Swagger sends it as: Authorization: Bearer <token>."
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    }
}

public sealed class CommonResponsesOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var methodAttributes = context.MethodInfo.GetCustomAttributes(true);
        var typeAttributes = context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? Array.Empty<object>();

        var isAnonymous = methodAttributes.OfType<AllowAnonymousAttribute>().Any();
        var requiresAuthentication = !isAnonymous &&
            (methodAttributes.OfType<AuthorizeAttribute>().Any() ||
             typeAttributes.OfType<AuthorizeAttribute>().Any());

        if (requiresAuthentication)
        {
            operation.Responses.TryAdd(
                "401",
                new OpenApiResponse { Description = "Authentication is required or the bearer token is invalid or expired." });
            operation.Responses.TryAdd(
                "403",
                new OpenApiResponse { Description = "The authenticated user lacks the role required by the endpoint policy." });
        }

        operation.Responses.TryAdd(
            "429",
            new OpenApiResponse { Description = "Rate limit exceeded. Retry after the interval in the Retry-After header." });
        operation.Responses.TryAdd(
            "500",
            new OpenApiResponse { Description = "Unexpected server error. The response includes a traceId; details are hidden outside Development." });
    }
}
