using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;

namespace FairHire.Tests.Domain;

public sealed class BlindProfileDetailTests
{
    [Fact]
    public void AddSkill_WithMatchingProfile_AddsSkill()
    {
        var profile = new BlindProfile(Guid.NewGuid(), "ANON-TEST", null, 1, null);
        var skill = new BlindProfileSkill(profile.Id, "C#", "Advanced");

        profile.AddSkill(skill);

        Assert.Single(profile.Skills);
        Assert.NotNull(profile.UpdatedAt);
    }

    [Fact]
    public void AddCertification_WithMismatchedProfile_ThrowsDomainException()
    {
        var profile = new BlindProfile(Guid.NewGuid(), "ANON-TEST", null, 1, null);
        var certification = new BlindProfileCertification(Guid.NewGuid(), "Azure", "Microsoft");

        Assert.Throws<DomainException>(() => profile.AddCertification(certification));
    }

    [Fact]
    public void AddLanguage_WithMatchingProfile_AddsLanguage()
    {
        var profile = new BlindProfile(Guid.NewGuid(), "ANON-TEST", null, 1, null);
        var language = new BlindProfileLanguage(profile.Id, "Portuguese", "Native");

        profile.AddLanguage(language);

        Assert.Single(profile.Languages);
    }
}
