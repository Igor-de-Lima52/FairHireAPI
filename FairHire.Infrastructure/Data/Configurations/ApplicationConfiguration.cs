using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class ApplicationConfiguration : IEntityTypeConfiguration<ApplicationEntity>
{
    public void Configure(EntityTypeBuilder<ApplicationEntity> builder)
    {
        builder.ToTable("Applications", table =>
        {
            table.HasCheckConstraint(
                "CK_Applications_CurrentStage",
                "[CurrentStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");

            table.HasCheckConstraint(
                "CK_Applications_Status",
                "[Status] IN ('Active', 'Hired', 'Rejected', 'Withdrawn')");
        });
        builder.HasKey(application => application.Id);
        builder.Property(application => application.Id).ValueGeneratedNever();

        builder.Property(application => application.CandidateId).IsRequired();
        builder.Property(application => application.JobId).IsRequired();
        builder.Property(application => application.CurrentStage)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(application => application.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(application => application.AppliedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(application => application.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(application => application.JobId);
        builder.HasIndex(application => application.CandidateId);
        builder.HasIndex(application => application.Status);
        builder.HasIndex(application => application.CurrentStage);
        builder.HasIndex(application => application.AppliedAt);
        builder.HasIndex(application => new { application.CandidateId, application.JobId });

        builder.HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(application => application.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Job>()
            .WithMany()
            .HasForeignKey(application => application.JobId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(application => application.PipelineEvents)
            .WithOne()
            .HasForeignKey(pipelineEvent => pipelineEvent.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(application => application.PipelineEvents)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(application => application.Evaluations)
            .WithOne()
            .HasForeignKey(evaluation => evaluation.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(application => application.Evaluations)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
