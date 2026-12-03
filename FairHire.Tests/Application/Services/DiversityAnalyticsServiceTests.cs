using FairHire.Application.Common.Exceptions;
using FairHire.Application.DTOs.DiversityAnalytics;
using FairHire.Application.Services;
using FairHire.Application.Validators.DiversityAnalytics;
using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using FairHire.Tests.Helpers;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Tests.Application.Services;

public sealed class DiversityAnalyticsServiceTests
{
    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_WithConsentingGroups_ReturnsPercentages()
    {
        var context = CreateContext(JobStatus.Open);

        for (var index = 0; index < 6; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female");
        }

        for (var index = 0; index < 4; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Male");
        }

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(
            new DiversityMetricsRequest(context.Job.Id));

        Assert.Equal(60d, metrics["Applied:Gender:Female"]);
        Assert.DoesNotContain(metrics.Keys, key => key.EndsWith(":Male", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_IgnoresSurveysWithoutConsent()
    {
        var context = CreateContext(JobStatus.Open);

        for (var index = 0; index < 5; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female", consentRecorded: true);
        }

        for (var index = 0; index < 10; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female", consentRecorded: false);
        }

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(context.Job.Id);

        Assert.Equal(100d, metrics["Applied:Gender:Female"]);
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_WhenGroupIsBelowThreshold_SuppressesMetric()
    {
        var context = CreateContext(JobStatus.Open);

        for (var index = 0; index < 5; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female");
        }

        for (var index = 0; index < 4; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Male");
        }

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(context.Job.Id);

        Assert.Contains("Applied:Gender:Female", metrics.Keys);
        Assert.DoesNotContain("Applied:Gender:Male", metrics.Keys);
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_RoundsPercentagesToTwoDecimals()
    {
        var context = CreateContext(JobStatus.Open);

        for (var index = 0; index < 5; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female");
        }

        for (var index = 0; index < 2; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Male");
        }

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(context.Job.Id);

        Assert.Equal(71.43d, metrics["Applied:Gender:Female"]);
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_WhenStageHasTooFewConsentingCandidates_ReturnsNoMetrics()
    {
        var context = CreateContext(JobStatus.Open);

        for (var index = 0; index < 4; index++)
        {
            AddApplicationWithSurvey(context, ApplicationStage.Applied, "Female");
        }

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(context.Job.Id);

        Assert.Empty(metrics);
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_WhenJobHasNoApplications_ReturnsEmpty()
    {
        var context = CreateContext(JobStatus.Open);

        var metrics = await context.Service.GetFunnelDiversityMetricsAsync(context.Job.Id);

        Assert.Empty(metrics);
    }

    [Fact]
    public async Task GetFunnelDiversityMetricsAsync_WhenJobDoesNotExist_ThrowsNotFoundException()
    {
        var context = CreateContext(JobStatus.Open);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            context.Service.GetFunnelDiversityMetricsAsync(Guid.NewGuid()));
    }

    private static TestContext CreateContext(JobStatus status)
    {
        var jobRepository = new FakeJobRepository();
        var applicationRepository = new FakeApplicationRepository();
        var surveyRepository = new FakeDiversitySurveyRepository();
        var job = new Job("Software Engineer", "Build services.", "Engineering", "Remote", status);
        jobRepository.Jobs.Add(job);

        var service = new DiversityAnalyticsService(
            jobRepository,
            applicationRepository,
            surveyRepository,
            new DiversityMetricsRequestValidator(),
            new DiversityReportRequestValidator());

        return new TestContext(service, jobRepository, applicationRepository, surveyRepository, job);
    }

    private static void AddApplicationWithSurvey(
        TestContext context,
        ApplicationStage stage,
        string gender,
        bool consentRecorded = true)
    {
        var candidateId = Guid.NewGuid();
        var application = CreateApplication(candidateId, context.Job.Id, stage);
        context.ApplicationRepository.Applications.Add(application);

        var survey = new DiversitySurvey(
            candidateId,
            gender: gender,
            raceOrEthnicity: "Not informed",
            disabilityStatus: "Not informed",
            consentRecorded: consentRecorded,
            consentTimestamp: consentRecorded ? DateTime.UtcNow : null);

        context.SurveyRepository.Surveys.Add(survey);
    }

    private static ApplicationEntity CreateApplication(Guid candidateId, Guid jobId, ApplicationStage stage)
    {
        var application = new ApplicationEntity(candidateId, jobId);

        if (stage == ApplicationStage.Applied)
        {
            return application;
        }

        if (stage == ApplicationStage.Rejected)
        {
            application.AdvanceTo(ApplicationStage.Rejected, "Test rejection.");
            return application;
        }

        var stages = new[]
        {
            ApplicationStage.Screening,
            ApplicationStage.Interview,
            ApplicationStage.Assessment,
            ApplicationStage.FinalReview,
            ApplicationStage.Hired
        };

        foreach (var nextStage in stages)
        {
            application.AdvanceTo(nextStage);

            if (nextStage == stage)
            {
                return application;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unsupported stage for test setup.");
    }

    private sealed record TestContext(
        DiversityAnalyticsService Service,
        FakeJobRepository JobRepository,
        FakeApplicationRepository ApplicationRepository,
        FakeDiversitySurveyRepository SurveyRepository,
        Job Job);
}
