using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateEvaluationConfiguration : IEntityTypeConfiguration<CandidateEvaluation>
{
    public void Configure(EntityTypeBuilder<CandidateEvaluation> builder)
    {
        builder.ToTable("CandidateEvaluations", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateEvaluations_Scores",
                "[TechnicalScore] >= 0 AND [TechnicalScore] <= 10 AND [ExperienceScore] >= 0 AND [ExperienceScore] <= 10 AND [ProblemSolvingScore] >= 0 AND [ProblemSolvingScore] <= 10 AND [CommunicationScore] >= 0 AND [CommunicationScore] <= 10 AND [OverallScore] >= 0 AND [OverallScore] <= 10");
        });
        builder.HasKey(evaluation => evaluation.Id);
        builder.Property(evaluation => evaluation.Id).ValueGeneratedNever();

        builder.Property(evaluation => evaluation.ApplicationId).IsRequired();
        builder.Property(evaluation => evaluation.EvaluatorId).IsRequired();
        builder.Property(evaluation => evaluation.TechnicalScore).HasPrecision(5, 2).IsRequired();
        builder.Property(evaluation => evaluation.ExperienceScore).HasPrecision(5, 2).IsRequired();
        builder.Property(evaluation => evaluation.ProblemSolvingScore).HasPrecision(5, 2).IsRequired();
        builder.Property(evaluation => evaluation.CommunicationScore).HasPrecision(5, 2).IsRequired();
        builder.Property(evaluation => evaluation.OverallScore).HasPrecision(5, 2).IsRequired();
        builder.Property(evaluation => evaluation.Feedback).HasMaxLength(4000);
        builder.Property(evaluation => evaluation.CreatedAt).HasColumnType("datetime2").IsRequired();

        builder.HasIndex(evaluation => new { evaluation.ApplicationId, evaluation.EvaluatorId });
        builder.HasIndex(evaluation => evaluation.EvaluatorId);
    }
}
