using FairHire.Domain.Entities;
using FairHire.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FairHire.Infrastructure.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        FairHireDbContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (await context.Jobs.AnyAsync(cancellationToken))
        {
            return;
        }

        var backendJob = new Job(
            "Backend Engineer",
            "Build and maintain the FairHire API and its recruitment workflows.",
            "Engineering",
            "Remote",
            JobStatus.Open);

        var dataJob = new Job(
            "Data Analyst",
            "Produce privacy-conscious diversity and fairness indicators for recruitment.",
            "People Analytics",
            "Sao Paulo",
            JobStatus.Draft);

        JobSelectionCriterion[] criteria =
        [
            new(backendJob.Id, "Technical depth", 40m, "API design, C#, .NET and SQL Server."),
            new(backendJob.Id, "Problem solving", 30m, "Structured reasoning and debugging."),
            new(backendJob.Id, "Communication", 30m, "Clear written and verbal communication."),
            new(dataJob.Id, "SQL and data modeling", 40m, "Querying and shaping analytical data."),
            new(dataJob.Id, "Statistical reasoning", 35m, "Interpreting metrics and uncertainty."),
            new(dataJob.Id, "Privacy awareness", 25m, "Handling sensitive data responsibly.")
        ];

        context.Jobs.AddRange(backendJob, dataJob);
        context.JobSelectionCriteria.AddRange(criteria);

        await context.SaveChangesAsync(cancellationToken);
    }
}
