using FairHire.Domain.Enums;
using FairHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Tests.Infrastructure;

public sealed class DatabaseSeederTests
{
    [Fact]
    public async Task SeedAsync_CreatesJobsCandidatesApplicationsAndProfiles()
    {
        await using var context = CreateContext();

        await DatabaseSeeder.SeedAsync(context);

        Assert.Equal(2, await context.Jobs.CountAsync());
        Assert.Equal(6, await context.JobSelectionCriteria.CountAsync());
        Assert.Equal(7, await context.Candidates.CountAsync());
        Assert.Equal(7, await context.Applications.CountAsync());
        Assert.Equal(7, await context.CandidateProfiles.CountAsync());
        Assert.Equal(21, await context.CandidateSkills.CountAsync());
        Assert.Equal(7, await context.CandidateCertifications.CountAsync());
        Assert.Equal(14, await context.CandidateLanguages.CountAsync());

        var demoCandidate = await context.Candidates
            .SingleAsync(candidate => candidate.Email == "demo.candidate@example.test");
        var demoProfile = await context.CandidateProfiles
            .SingleAsync(profile => profile.CandidateId == demoCandidate.Id);

        Assert.Equal(7, demoProfile.YearsOfExperience);
        Assert.Equal("BSc Computer Science", demoProfile.Education);
        Assert.Contains("demo.candidate@example.test", demoProfile.ProfessionalSummary);

        var backendJob = await context.Jobs.SingleAsync(job => job.Title == "Backend Engineer");
        Assert.Equal(JobStatus.Open, backendJob.Status);

        var dataJob = await context.Jobs.SingleAsync(job => job.Title == "Data Analyst");
        Assert.Equal(JobStatus.Draft, dataJob.Status);

        var stages = await context.Applications
            .Select(application => application.CurrentStage)
            .ToListAsync();

        Assert.Contains(ApplicationStage.Applied, stages);
        Assert.Contains(ApplicationStage.Screening, stages);
        Assert.Contains(ApplicationStage.Interview, stages);
        Assert.Contains(ApplicationStage.Assessment, stages);
        Assert.Contains(ApplicationStage.FinalReview, stages);
        Assert.Contains(ApplicationStage.Hired, stages);
        Assert.Contains(ApplicationStage.Rejected, stages);

        var hired = await context.Applications
            .SingleAsync(application => application.CurrentStage == ApplicationStage.Hired);
        Assert.Equal(ApplicationStatus.Hired, hired.Status);

        var rejected = await context.Applications
            .SingleAsync(application => application.CurrentStage == ApplicationStage.Rejected);
        Assert.Equal(ApplicationStatus.Rejected, rejected.Status);
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent()
    {
        await using var context = CreateContext();

        await DatabaseSeeder.SeedAsync(context);
        await DatabaseSeeder.SeedAsync(context);

        Assert.Equal(2, await context.Jobs.CountAsync());
        Assert.Equal(6, await context.JobSelectionCriteria.CountAsync());
        Assert.Equal(7, await context.Candidates.CountAsync());
        Assert.Equal(7, await context.Applications.CountAsync());
        Assert.Equal(7, await context.CandidateProfiles.CountAsync());
        Assert.Equal(21, await context.CandidateSkills.CountAsync());
        Assert.Equal(7, await context.CandidateCertifications.CountAsync());
        Assert.Equal(14, await context.CandidateLanguages.CountAsync());
    }

    private static FairHireDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<FairHireDbContext>()
            .UseInMemoryDatabase($"FairHireSeederTests-{Guid.NewGuid()}")
            .Options;

        return new FairHireDbContext(options);
    }
}
