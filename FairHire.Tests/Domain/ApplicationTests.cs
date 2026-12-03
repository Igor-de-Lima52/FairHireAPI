using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Domain;

public sealed class ApplicationTests
{
    [Fact]
    public void Constructor_WithValidIds_StartsAtAppliedStageAndActiveStatus()
    {
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());

        Assert.NotEqual(Guid.Empty, application.Id);
        Assert.Equal(ApplicationStage.Applied, application.CurrentStage);
        Assert.Equal(ApplicationStatus.Active, application.Status);
        Assert.Equal(DateTimeKind.Utc, application.AppliedAt.Kind);
        Assert.Empty(application.PipelineEvents);
        Assert.Empty(application.Evaluations);
    }

    [Fact]
    public void Constructor_WithEmptyCandidateId_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ApplicationEntity(Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructor_WithEmptyJobId_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ApplicationEntity(Guid.NewGuid(), Guid.Empty));
    }
}
