using FairHire.Application.Common.Exceptions;
using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Application.Services;
using FairHire.Application.Validators.FairnessAudit;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Tests.Helpers;

namespace FairHire.Tests.Application.Services;

public sealed class FairnessAuditServiceTests
{
    [Fact]
    public async Task AuditSelectionCriteriaAsync_WithBalancedCriteria_ReturnsNoFindings()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 60m, "Technical depth.");
        AddCriterion(context, "Experience", 40m, "Relevant experience.");

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Empty(findings);
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WhenNoCriteriaExist_ReturnsFinding()
    {
        var context = CreateContext();

        var findings = await context.Service.AuditSelectionCriteriaAsync(
            new FairnessAuditRequest(context.Job.Id));

        Assert.Single(findings);
        Assert.Contains("No selection criteria", findings.Single(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WhenWeightsDoNotTotalOneHundred_ReturnsFinding()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 60m, "Technical depth.");
        AddCriterion(context, "Experience", 30m, "Relevant experience.");

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Contains(findings, finding => finding.Contains("90%", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WhenNoActiveCriteriaExist_ReturnsFinding()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 100m, "Technical depth.", isActive: false);

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Contains(findings, finding => finding.Contains("No active", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WithSingleActiveCriterion_ReturnsHeuristicFinding()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 100m, "Technical depth.");

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Contains(findings, finding => finding.Contains("Only one active", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WithDuplicateNames_ReturnsFinding()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 50m, "Technical depth.");
        AddCriterion(context, "technical", 50m, "Technical depth duplicate.");

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Contains(findings, finding => finding.Contains("unique", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WhenActiveCriterionHasNoDescription_ReturnsFinding()
    {
        var context = CreateContext();
        AddCriterion(context, "Technical", 60m, "Technical depth.");
        AddCriterion(context, "Experience", 40m, description: null);

        var findings = await context.Service.AuditSelectionCriteriaAsync(context.Job.Id);

        Assert.Contains(findings, finding => finding.Contains("no description", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AuditSelectionCriteriaAsync_WhenJobDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.AuditSelectionCriteriaAsync(Guid.NewGuid()));
    }

    private static TestContext CreateContext()
    {
        var jobRepository = new FakeJobRepository();
        var criterionRepository = new FakeJobSelectionCriterionRepository();
        var auditLogRepository = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var job = new Job("Software Engineer", "Build services.", "Engineering", "Remote", JobStatus.Open);
        jobRepository.Jobs.Add(job);

        var service = new FairnessAuditService(
            jobRepository,
            criterionRepository,
            auditLogRepository,
            unitOfWork,
            new FairnessAuditRequestValidator(),
            new CreateSelectionCriterionRequestValidator(),
            new UpdateSelectionCriterionRequestValidator(),
            new AuditLogQueryValidator());

        return new TestContext(service, jobRepository, criterionRepository, job);
    }

    private static void AddCriterion(
        TestContext context,
        string name,
        decimal weight,
        string? description,
        bool isActive = true)
    {
        context.CriterionRepository.Criteria.Add(new JobSelectionCriterion(
            context.Job.Id,
            name,
            weight,
            description,
            isActive));
    }

    private sealed record TestContext(
        FairnessAuditService Service,
        FakeJobRepository JobRepository,
        FakeJobSelectionCriterionRepository CriterionRepository,
        Job Job);
}
