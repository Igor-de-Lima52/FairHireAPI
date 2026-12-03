using System.Reflection;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;

namespace FairHire.Tests.Domain;

public sealed class BlindProfileTests
{
    private static readonly HashSet<string> ForbiddenPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "FullName",
        "Email",
        "Phone",
        "CPF",
        "Address",
        "DateOfBirth",
        "Gender",
        "RaceOrEthnicity"
    };

    [Fact]
    public void Constructor_WithEmptyAnonymousCode_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new BlindProfile(Guid.NewGuid(), "  ", null, 0, null));
    }

    [Fact]
    public void Constructor_WithValidData_StartsPendingAndHoldsNoPersonalIdentifiers()
    {
        var blindProfile = new BlindProfile(
            Guid.NewGuid(),
            "ANON-7F3C9A",
            "Computer Science",
            5,
            "Backend developer focused on distributed systems.");

        Assert.Equal(EvaluationStatus.Pending, blindProfile.EvaluationStatus);
        Assert.Equal(DateTimeKind.Utc, blindProfile.CreatedAt.Kind);

        var exposedProperties = typeof(BlindProfile)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name);

        Assert.DoesNotContain(exposedProperties, name => ForbiddenPropertyNames.Contains(name));
    }

    [Fact]
    public void ChangeEvaluationStatus_UpdatesStatusAndUpdatedAt()
    {
        var blindProfile = new BlindProfile(Guid.NewGuid(), "ANON-123", null, 1, null);

        blindProfile.ChangeEvaluationStatus(EvaluationStatus.InProgress);

        Assert.Equal(EvaluationStatus.InProgress, blindProfile.EvaluationStatus);
        Assert.NotNull(blindProfile.UpdatedAt);
    }
}
