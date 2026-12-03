using System.Reflection;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.Mapping;
using FairHire.Domain.Entities;

namespace FairHire.Tests.Application.Mapping;

public sealed class BlindProfileMapperTests
{
    [Fact]
    public void ToDto_MapsProfileAndDetails()
    {
        var profile = new BlindProfile(
            Guid.NewGuid(),
            "ANON-TEST",
            "Computer Science",
            5,
            "Backend developer.");

        profile.AddSkill(new BlindProfileSkill(profile.Id, "C#", "Advanced"));
        profile.AddCertification(new BlindProfileCertification(profile.Id, "Azure", "Microsoft"));
        profile.AddLanguage(new BlindProfileLanguage(profile.Id, "English", "Advanced"));

        var dto = BlindProfileMapper.ToDto(profile);

        Assert.Equal(profile.Id, dto.Id);
        Assert.Equal(profile.ApplicationId, dto.ApplicationId);
        Assert.Equal(profile.AnonymousCandidateCode, dto.AnonymousCandidateCode);
        Assert.Equal(profile.Education, dto.Education);
        Assert.Equal(profile.YearsOfExperience, dto.YearsOfExperience);
        Assert.Single(dto.Skills);
        Assert.Single(dto.Certifications);
        Assert.Single(dto.Languages);
    }

    [Fact]
    public void BlindProfileDto_DoesNotExposeDirectIdentifierProperties()
    {
        var forbiddenProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "FullName",
            "Email",
            "Phone",
            "CPF",
            "Address",
            "DateOfBirth",
            "Gender",
            "RaceOrEthnicity",
            "DisabilityStatus",
            "CandidateId"
        };

        var exposedProperties = typeof(BlindProfileDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name);

        Assert.DoesNotContain(exposedProperties, name => forbiddenProperties.Contains(name));
    }
}
