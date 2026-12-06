using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Infrastructure.Data;

public static class DatabaseSeeder
{
    private static readonly ApplicationStage[] PipelineStages =
    [
        ApplicationStage.Applied,
        ApplicationStage.Screening,
        ApplicationStage.Interview,
        ApplicationStage.Assessment,
        ApplicationStage.FinalReview
    ];

    public static async Task SeedAsync(
        FairHireDbContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var backendJob = await EnsureJobAsync(
            context,
            "Backend Engineer",
            "Build and maintain the FairHire API and its recruitment workflows.",
            "Engineering",
            "Remote",
            JobStatus.Open,
            cancellationToken);

        var dataJob = await EnsureJobAsync(
            context,
            "Data Analyst",
            "Produce privacy-conscious diversity and fairness indicators for recruitment.",
            "People Analytics",
            "Sao Paulo",
            JobStatus.Draft,
            cancellationToken);

        await EnsureCriterionAsync(context, backendJob.Id, "Technical depth", 40m, "API design, C#, .NET and SQL Server.", cancellationToken);
        await EnsureCriterionAsync(context, backendJob.Id, "Problem solving", 30m, "Structured reasoning and debugging.", cancellationToken);
        await EnsureCriterionAsync(context, backendJob.Id, "Communication", 30m, "Clear written and verbal communication.", cancellationToken);
        await EnsureCriterionAsync(context, dataJob.Id, "SQL and data modeling", 40m, "Querying and shaping analytical data.", cancellationToken);
        await EnsureCriterionAsync(context, dataJob.Id, "Statistical reasoning", 35m, "Interpreting metrics and uncertainty.", cancellationToken);
        await EnsureCriterionAsync(context, dataJob.Id, "Privacy awareness", 25m, "Handling sensitive data responsibly.", cancellationToken);

        var seededApplications = new (string FullName, string Email, ApplicationStage Stage, string Education, int YearsOfExperience, string ProfessionalSummary)[]
        {
            ("Demo Candidate", "demo.candidate@example.test", ApplicationStage.Applied,
                "BSc Computer Science",
                7,
                "Backend engineer focused on C#, .NET and SQL Server. Reach me at demo.candidate@example.test or (11) 98765-4321."),
            ("Ana Souza", "demo.candidate2@example.test", ApplicationStage.Screening,
                "BSc Information Systems",
                4,
                "Backend developer with experience in APIs and relational databases."),
            ("Bruno Lima", "demo.candidate3@example.test", ApplicationStage.Interview,
                "BSc Software Engineering",
                6,
                "Software engineer focused on distributed systems and SQL Server."),
            ("Camila Rocha", "demo.candidate4@example.test", ApplicationStage.Assessment,
                "MSc Computer Science",
                8,
                "Senior backend engineer with cloud and data modeling experience."),
            ("Diego Alves", "demo.candidate5@example.test", ApplicationStage.FinalReview,
                "BSc Computer Science",
                5,
                "Backend engineer with strong API design and problem-solving skills."),
            ("Elisa Martins", "demo.candidate6@example.test", ApplicationStage.Hired,
                "MSc Software Engineering",
                9,
                "Lead backend engineer experienced in .NET, SQL Server and mentoring."),
            ("Felipe Costa", "demo.candidate7@example.test", ApplicationStage.Rejected,
                "BSc Information Technology",
                3,
                "Backend developer with growing experience in C# and SQL.")
        };

        foreach (var (fullName, email, stage, education, yearsOfExperience, professionalSummary) in seededApplications)
        {
            var candidate = await EnsureCandidateAsync(context, fullName, email, cancellationToken);
            await EnsureApplicationAsync(context, candidate.Id, backendJob.Id, stage, cancellationToken);
            await EnsureCandidateProfileAsync(
                context,
                candidate.Id,
                education,
                yearsOfExperience,
                professionalSummary,
                cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Job> EnsureJobAsync(
        FairHireDbContext context,
        string title,
        string description,
        string department,
        string location,
        JobStatus status,
        CancellationToken cancellationToken)
    {
        var job = await context.Jobs
            .FirstOrDefaultAsync(existing => existing.Title == title, cancellationToken);

        if (job is not null)
        {
            return job;
        }

        job = new Job(title, description, department, location, status);
        context.Jobs.Add(job);
        return job;
    }

    private static async Task EnsureCriterionAsync(
        FairHireDbContext context,
        Guid jobId,
        string name,
        decimal weight,
        string description,
        CancellationToken cancellationToken)
    {
        var exists = await context.JobSelectionCriteria
            .AnyAsync(criterion => criterion.JobId == jobId && criterion.Name == name, cancellationToken);

        if (exists)
        {
            return;
        }

        context.JobSelectionCriteria.Add(new JobSelectionCriterion(jobId, name, weight, description));
    }

    private static async Task<Candidate> EnsureCandidateAsync(
        FairHireDbContext context,
        string fullName,
        string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();

        var candidate = await context.Candidates
            .FirstOrDefaultAsync(existing => existing.Email.ToUpper() == normalizedEmail, cancellationToken);

        if (candidate is not null)
        {
            return candidate;
        }

        candidate = new Candidate(fullName, email);
        context.Candidates.Add(candidate);

        if (context.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            context.Entry(candidate).Property<string>("NormalizedEmail").CurrentValue = normalizedEmail;
        }

        return candidate;
    }

    private static async Task EnsureCandidateProfileAsync(
        FairHireDbContext context,
        Guid candidateId,
        string? education,
        int yearsOfExperience,
        string? professionalSummary,
        CancellationToken cancellationToken)
    {
        var exists = await context.CandidateProfiles
            .AnyAsync(profile => profile.CandidateId == candidateId, cancellationToken);

        if (exists)
        {
            return;
        }

        var profile = new CandidateProfile(candidateId, education, yearsOfExperience, professionalSummary);

        profile.AddSkill(new CandidateSkill(profile.Id, "C#", "Advanced"));
        profile.AddSkill(new CandidateSkill(profile.Id, "SQL Server", "Advanced"));
        profile.AddSkill(new CandidateSkill(profile.Id, "Communication", "Intermediate"));
        profile.AddCertification(new CandidateCertification(profile.Id, "Azure Fundamentals", "Microsoft"));
        profile.AddLanguage(new CandidateLanguage(profile.Id, "Portuguese", "Native"));
        profile.AddLanguage(new CandidateLanguage(profile.Id, "English", "Advanced"));

        context.CandidateProfiles.Add(profile);
    }

    private static async Task EnsureApplicationAsync(
        FairHireDbContext context,
        Guid candidateId,
        Guid jobId,
        ApplicationStage targetStage,
        CancellationToken cancellationToken)
    {
        var exists = await context.Applications
            .AnyAsync(
                application => application.CandidateId == candidateId && application.JobId == jobId,
                cancellationToken);

        if (exists)
        {
            return;
        }

        var application = new ApplicationEntity(candidateId, jobId);

        AdvanceToStage(application, targetStage);

        context.Applications.Add(application);
    }

    private static void AdvanceToStage(ApplicationEntity application, ApplicationStage targetStage)
    {
        if (targetStage == ApplicationStage.Applied)
        {
            return;
        }

        if (targetStage == ApplicationStage.Rejected)
        {
            application.AdvanceTo(ApplicationStage.Rejected, "Not selected during the seeded demo evaluation.");
            return;
        }

        var targetIndex = targetStage == ApplicationStage.Hired
            ? PipelineStages.Length - 1
            : Array.IndexOf(PipelineStages, targetStage);

        for (var index = 1; index <= targetIndex; index++)
        {
            application.AdvanceTo(PipelineStages[index]);
        }

        if (targetStage == ApplicationStage.Hired)
        {
            application.AdvanceTo(ApplicationStage.Hired);
        }
    }
}
