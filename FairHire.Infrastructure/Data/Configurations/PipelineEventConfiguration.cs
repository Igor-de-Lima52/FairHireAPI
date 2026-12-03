using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class PipelineEventConfiguration : IEntityTypeConfiguration<PipelineEvent>
{
    public void Configure(EntityTypeBuilder<PipelineEvent> builder)
    {
        builder.ToTable("PipelineEvents", table =>
        {
            table.HasCheckConstraint(
                "CK_PipelineEvents_PreviousStage",
                "[PreviousStage] IS NULL OR [PreviousStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");

            table.HasCheckConstraint(
                "CK_PipelineEvents_NewStage",
                "[NewStage] IN ('Applied', 'Screening', 'Interview', 'Assessment', 'FinalReview', 'Hired', 'Rejected')");

            table.HasCheckConstraint(
                "CK_PipelineEvents_StageChanged",
                "[PreviousStage] IS NULL OR [PreviousStage] <> [NewStage]");
        });
        builder.HasKey(pipelineEvent => pipelineEvent.Id);
        builder.Property(pipelineEvent => pipelineEvent.Id).ValueGeneratedNever();

        builder.Property(pipelineEvent => pipelineEvent.ApplicationId).IsRequired();
        builder.Property(pipelineEvent => pipelineEvent.PreviousStage)
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(pipelineEvent => pipelineEvent.NewStage)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(pipelineEvent => pipelineEvent.ChangedBy).IsRequired();
        builder.Property(pipelineEvent => pipelineEvent.Reason).HasMaxLength(500);
        builder.Property(pipelineEvent => pipelineEvent.Notes).HasMaxLength(2000);
        builder.Property(pipelineEvent => pipelineEvent.CreatedAt).HasColumnType("datetime2").IsRequired();

        builder.HasIndex(pipelineEvent => new { pipelineEvent.ApplicationId, pipelineEvent.CreatedAt });
        builder.HasIndex(pipelineEvent => pipelineEvent.NewStage);
    }
}
