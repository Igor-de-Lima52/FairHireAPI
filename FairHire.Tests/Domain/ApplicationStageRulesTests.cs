using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;
using FairHire.Domain.Rules;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Domain;

public sealed class ApplicationStageRulesTests
{
    [Fact]
    public void EnsureValidTransition_WhenMovingToNextStage_DoesNotThrow()
    {
        ApplicationStageRules.EnsureValidTransition(ApplicationStage.Applied, ApplicationStage.Screening, null);
    }

    [Fact]
    public void EnsureValidTransition_WhenSkippingStage_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ApplicationStageRules.EnsureValidTransition(ApplicationStage.Applied, ApplicationStage.Interview, null));
    }

    [Fact]
    public void EnsureValidTransition_WhenRejectingWithoutReason_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ApplicationStageRules.EnsureValidTransition(ApplicationStage.Screening, ApplicationStage.Rejected, null));
    }

    [Fact]
    public void EnsureValidTransition_WhenRejectingWithReason_DoesNotThrow()
    {
        ApplicationStageRules.EnsureValidTransition(
            ApplicationStage.Screening,
            ApplicationStage.Rejected,
            "Requirements were not met.");
    }

    [Fact]
    public void EnsureValidTransition_FromTerminalStage_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            ApplicationStageRules.EnsureValidTransition(ApplicationStage.Hired, ApplicationStage.Screening, null));
    }

    [Fact]
    public void AdvanceTo_WhenMovingToScreening_UpdatesStageStatusAndTimestamp()
    {
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());

        application.AdvanceTo(ApplicationStage.Screening);

        Assert.Equal(ApplicationStage.Screening, application.CurrentStage);
        Assert.Equal(ApplicationStatus.Active, application.Status);
        Assert.NotNull(application.UpdatedAt);
    }

    [Fact]
    public void AdvanceTo_WhenHired_UpdatesStatusToHired()
    {
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());
        application.AdvanceTo(ApplicationStage.Screening);
        application.AdvanceTo(ApplicationStage.Interview);
        application.AdvanceTo(ApplicationStage.Assessment);
        application.AdvanceTo(ApplicationStage.FinalReview);

        application.AdvanceTo(ApplicationStage.Hired);

        Assert.Equal(ApplicationStage.Hired, application.CurrentStage);
        Assert.Equal(ApplicationStatus.Hired, application.Status);
    }

    [Fact]
    public void AdvanceTo_WhenRejectedWithReason_UpdatesStatusToRejected()
    {
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());

        application.AdvanceTo(ApplicationStage.Rejected, "Position closed.");

        Assert.Equal(ApplicationStage.Rejected, application.CurrentStage);
        Assert.Equal(ApplicationStatus.Rejected, application.Status);
    }

    [Fact]
    public void AdvanceTo_WhenRejectedWithoutReason_ThrowsDomainException()
    {
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());

        Assert.Throws<DomainException>(() => application.AdvanceTo(ApplicationStage.Rejected));
    }
}
