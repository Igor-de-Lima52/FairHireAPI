using FairHire.Application.Common.Exceptions;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Application.Services;
using FairHire.Application.Validators.SelectionPipeline;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Domain.Exceptions;
using FairHire.Tests.Helpers;
using ApplicationValidationException = FairHire.Application.Common.Exceptions.ValidationException;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Application.Services;

public sealed class SelectionPipelineServiceTests
{
    [Fact]
    public async Task AdvanceStageAsync_WithValidTransition_UpdatesApplicationAndRecordsTrail()
    {
        var context = CreateContext();
        var changedBy = Guid.NewGuid();

        await context.Service.AdvanceStageAsync(
            new AdvanceApplicationStageRequest(
                context.Application.Id,
                ApplicationStage.Screening,
                changedBy,
                Notes: "Initial screening."));

        Assert.Equal(ApplicationStage.Screening, context.Application.CurrentStage);
        Assert.Equal(ApplicationStatus.Active, context.Application.Status);
        Assert.NotNull(context.Application.UpdatedAt);

        var pipelineEvent = Assert.Single(context.PipelineEventRepository.Events);
        Assert.Equal(ApplicationStage.Applied, pipelineEvent.PreviousStage);
        Assert.Equal(ApplicationStage.Screening, pipelineEvent.NewStage);
        Assert.Equal(changedBy, pipelineEvent.ChangedBy);

        var auditLog = Assert.Single(context.AuditLogRepository.AuditLogs);
        Assert.Equal(changedBy, auditLog.ActorId);
        Assert.Equal("Application", auditLog.EntityType);
        Assert.Equal(1, context.UnitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task AdvanceStageAsync_WhenRejectedWithReason_SetsRejectedStatus()
    {
        var context = CreateContext();
        context.Application.AdvanceTo(ApplicationStage.Screening);

        await context.Service.AdvanceStageAsync(
            new AdvanceApplicationStageRequest(
                context.Application.Id,
                ApplicationStage.Rejected,
                Guid.NewGuid(),
                Reason: "Requirements were not met."));

        Assert.Equal(ApplicationStage.Rejected, context.Application.CurrentStage);
        Assert.Equal(ApplicationStatus.Rejected, context.Application.Status);
        Assert.Equal("Requirements were not met.", Assert.Single(context.PipelineEventRepository.Events).Reason);
    }

    [Fact]
    public async Task AdvanceStageAsync_WhenRejectedWithoutReason_ThrowsValidationException()
    {
        var context = CreateContext();

        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            context.Service.AdvanceStageAsync(
                new AdvanceApplicationStageRequest(
                    context.Application.Id,
                    ApplicationStage.Rejected,
                    Guid.NewGuid())));
    }

    [Fact]
    public async Task AdvanceStageAsync_WhenSkippingStage_ThrowsDomainException()
    {
        var context = CreateContext();

        await Assert.ThrowsAsync<DomainException>(() =>
            context.Service.AdvanceStageAsync(
                new AdvanceApplicationStageRequest(
                    context.Application.Id,
                    ApplicationStage.Interview,
                    Guid.NewGuid())));

        Assert.Empty(context.PipelineEventRepository.Events);
        Assert.Empty(context.AuditLogRepository.AuditLogs);
        Assert.Equal(0, context.UnitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task AdvanceStageAsync_WhenMovingBackwards_ThrowsDomainException()
    {
        var context = CreateContext();
        context.Application.AdvanceTo(ApplicationStage.Screening);
        context.Application.AdvanceTo(ApplicationStage.Interview);

        await Assert.ThrowsAsync<DomainException>(() =>
            context.Service.AdvanceStageAsync(
                new AdvanceApplicationStageRequest(
                    context.Application.Id,
                    ApplicationStage.Screening,
                    Guid.NewGuid())));
    }

    [Fact]
    public async Task AdvanceStageAsync_FromTerminalStage_ThrowsDomainException()
    {
        var context = CreateContext();
        context.Application.AdvanceTo(ApplicationStage.Screening);
        context.Application.AdvanceTo(ApplicationStage.Interview);
        context.Application.AdvanceTo(ApplicationStage.Assessment);
        context.Application.AdvanceTo(ApplicationStage.FinalReview);
        context.Application.AdvanceTo(ApplicationStage.Hired);

        await Assert.ThrowsAsync<DomainException>(() =>
            context.Service.AdvanceStageAsync(
                new AdvanceApplicationStageRequest(
                    context.Application.Id,
                    ApplicationStage.Screening,
                    Guid.NewGuid())));
    }

    [Fact]
    public async Task AdvanceStageAsync_WhenApplicationDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.AdvanceStageAsync(
                new AdvanceApplicationStageRequest(
                    Guid.NewGuid(),
                    ApplicationStage.Screening,
                    Guid.NewGuid())));
    }

    [Fact]
    public async Task GetPipelineHistoryAsync_ReturnsMappedEvents()
    {
        var context = CreateContext();
        var first = PipelineEvent.Create(
            context.Application.Id,
            null,
            ApplicationStage.Applied,
            Guid.NewGuid());
        var second = PipelineEvent.Create(
            context.Application.Id,
            ApplicationStage.Applied,
            ApplicationStage.Screening,
            Guid.NewGuid());

        context.PipelineEventRepository.Events.Add(first);
        context.PipelineEventRepository.Events.Add(second);

        var history = await context.Service.GetPipelineHistoryAsync(context.Application.Id);

        Assert.Equal(2, history.Count);
        Assert.Contains(history, item => item.NewStage == ApplicationStage.Applied);
        Assert.Contains(history, item => item.NewStage == ApplicationStage.Screening);
    }

    private static TestContext CreateContext()
    {
        var applicationRepository = new FakeApplicationRepository();
        var pipelineEventRepository = new FakePipelineEventRepository();
        var auditLogRepository = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var application = new ApplicationEntity(Guid.NewGuid(), Guid.NewGuid());
        applicationRepository.Applications.Add(application);

        var service = new SelectionPipelineService(
            applicationRepository,
            pipelineEventRepository,
            auditLogRepository,
            unitOfWork,
            new AdvanceApplicationStageRequestValidator());

        return new TestContext(
            service,
            pipelineEventRepository,
            auditLogRepository,
            unitOfWork,
            application);
    }

    private sealed record TestContext(
        SelectionPipelineService Service,
        FakePipelineEventRepository PipelineEventRepository,
        FakeAuditLogRepository AuditLogRepository,
        FakeUnitOfWork UnitOfWork,
        ApplicationEntity Application);
}

