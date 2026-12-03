using System.Reflection;
using FairHire.API.Controllers;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.Services;
using FairHire.Domain.Entities;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.Tests.Architecture;

public sealed class ArchitectureTests
{
    private static readonly Assembly DomainAssembly = typeof(Job).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(AuthenticationService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(FairHireDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(AuthController).Assembly;

    [Fact]
    public void Domain_DoesNotDependOnOtherFairHireProjects()
    {
        var fairHireReferences = ReferencedProjectNames(DomainAssembly);

        Assert.Empty(fairHireReferences);
    }

    [Fact]
    public void Application_DependsOnDomainButNotInfrastructureOrApi()
    {
        var references = ReferencedProjectNames(ApplicationAssembly);

        Assert.Contains("FairHire.Domain", references);
        Assert.DoesNotContain("FairHire.Infrastructure", references);
        Assert.DoesNotContain("FairHire.API", references);
    }

    [Fact]
    public void Infrastructure_DependsOnApplicationAndDomainButNotApi()
    {
        var references = ReferencedProjectNames(InfrastructureAssembly);

        Assert.Contains("FairHire.Domain", references);
        Assert.Contains("FairHire.Application", references);
        Assert.DoesNotContain("FairHire.API", references);
    }

    [Fact]
    public void Api_ComposesApplicationAndInfrastructure()
    {
        var references = ReferencedProjectNames(ApiAssembly);

        Assert.Contains("FairHire.Application", references);
        Assert.Contains("FairHire.Infrastructure", references);
    }

    [Fact]
    public void Controllers_DoNotDependOnPersistenceTypes()
    {
        var controllerTypes = ApiAssembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(AuthController).Namespace)
            .ToArray();

        foreach (var controllerType in controllerTypes)
        {
            var persistedFields = controllerType
                .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(field => field.FieldType.Assembly == InfrastructureAssembly)
                .Select(field => $"{controllerType.Name}.{field.Name}:{field.FieldType.Name}")
                .ToArray();

            Assert.Empty(persistedFields);
        }
    }

    [Fact]
    public void ControllerActions_DoNotReturnSensitiveDomainEntities()
    {
        var sensitiveTypes = new[]
        {
            typeof(Candidate),
            typeof(CandidateProfile),
            typeof(DiversitySurvey),
            typeof(ApplicationUser)
        };
        var controllerTypes = ApiAssembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(AuthController).Namespace)
            .ToArray();

        foreach (var controllerType in controllerTypes)
        {
            foreach (var method in controllerType.GetMethods(
                         BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                var returnedTypes = EnumerateReturnTypes(method.ReturnType).ToArray();

                Assert.DoesNotContain(returnedTypes, type => sensitiveTypes.Contains(type));
            }
        }
    }

    [Fact]
    public void BlindProfileDto_DoesNotExposeDirectCandidateIdentity()
    {
        string[] forbiddenProperties =
        [
            "FullName",
            "Email",
            "Phone",
            "CPF",
            "Address",
            "DateOfBirth",
            "Gender",
            "Race",
            "Ethnicity",
            "DisabilityStatus",
            "CandidateId"
        ];

        var exposed = typeof(BlindProfileDto)
            .GetProperties()
            .Select(property => property.Name)
            .ToArray();

        Assert.DoesNotContain(exposed, property => forbiddenProperties.Contains(
            property,
            StringComparer.OrdinalIgnoreCase));
        Assert.Contains(nameof(BlindProfileDto.AnonymousCandidateCode), exposed);
    }

    private static string[] ReferencedProjectNames(Assembly assembly)
    {
        return assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null && name.StartsWith("FairHire.", StringComparison.Ordinal))
            .Cast<string>()
            .ToArray();
    }

    private static IEnumerable<Type> EnumerateReturnTypes(Type type)
    {
        if (type.IsArray)
        {
            foreach (var elementType in EnumerateReturnTypes(type.GetElementType()!))
            {
                yield return elementType;
            }

            yield break;
        }

        if (type.IsGenericType)
        {
            yield return type;

            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var argumentType in EnumerateReturnTypes(argument))
                {
                    yield return argumentType;
                }
            }

            yield break;
        }

        yield return type;
    }
}
