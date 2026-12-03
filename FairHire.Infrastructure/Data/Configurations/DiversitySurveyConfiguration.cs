using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class DiversitySurveyConfiguration : IEntityTypeConfiguration<DiversitySurvey>
{
    public void Configure(EntityTypeBuilder<DiversitySurvey> builder)
    {
        builder.ToTable("DiversitySurveys", "privacy", table =>
        {
            table.HasCheckConstraint(
                "CK_DiversitySurveys_Consent",
                "([ConsentRecorded] = 1 AND [ConsentTimestamp] IS NOT NULL) OR ([ConsentRecorded] = 0 AND [ConsentTimestamp] IS NULL)");
        });
        builder.HasKey(survey => survey.Id);
        builder.Property(survey => survey.Id).ValueGeneratedNever();

        builder.Property(survey => survey.CandidateId).IsRequired();
        builder.Property(survey => survey.Gender).HasMaxLength(100);
        builder.Property(survey => survey.RaceOrEthnicity).HasMaxLength(100);
        builder.Property(survey => survey.DisabilityStatus).HasMaxLength(100);
        builder.Property(survey => survey.ConsentRecorded).IsRequired();
        builder.Property(survey => survey.ConsentTimestamp).HasColumnType("datetime2");
        builder.Property(survey => survey.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(survey => survey.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(survey => survey.CandidateId)
            .IsUnique()
            .HasDatabaseName("UX_DiversitySurveys_CandidateId");

        builder.HasIndex(survey => survey.ConsentRecorded);

        builder.HasOne<Candidate>()
            .WithOne()
            .HasForeignKey<DiversitySurvey>(survey => survey.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
