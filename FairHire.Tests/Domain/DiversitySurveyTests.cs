using FairHire.Domain.Entities;
using FairHire.Domain.Exceptions;

namespace FairHire.Tests.Domain;

public sealed class DiversitySurveyTests
{
    [Fact]
    public void Constructor_WithConsentRecordedButNoTimestamp_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new DiversitySurvey(Guid.NewGuid(), consentRecorded: true));
    }

    [Fact]
    public void Constructor_WithoutConsentButWithTimestamp_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new DiversitySurvey(Guid.NewGuid(), consentRecorded: false, consentTimestamp: DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_WithConsentAndTimestamp_RecordsConsent()
    {
        var timestamp = DateTime.UtcNow;

        var survey = new DiversitySurvey(
            Guid.NewGuid(),
            gender: "Prefer not to say",
            consentRecorded: true,
            consentTimestamp: timestamp);

        Assert.True(survey.ConsentRecorded);
        Assert.Equal(DateTimeKind.Utc, survey.ConsentTimestamp!.Value.Kind);
    }
}
