using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class JobSelectionCriterionConfiguration : IEntityTypeConfiguration<JobSelectionCriterion>
{
    public void Configure(EntityTypeBuilder<JobSelectionCriterion> builder)
    {
        builder.ToTable("JobSelectionCriteria", table =>
        {
            table.HasCheckConstraint(
                "CK_JobSelectionCriteria_Weight",
                "[Weight] > 0 AND [Weight] <= 100");
        });
        builder.HasKey(criterion => criterion.Id);
        builder.Property(criterion => criterion.Id).ValueGeneratedNever();

        builder.Property(criterion => criterion.JobId).IsRequired();
        builder.Property(criterion => criterion.Name).IsRequired().HasMaxLength(200);
        builder.Property(criterion => criterion.Description).HasMaxLength(2000);
        builder.Property(criterion => criterion.Weight).HasPrecision(5, 2).IsRequired();
        builder.Property(criterion => criterion.IsActive).IsRequired();
        builder.Property(criterion => criterion.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(criterion => criterion.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(criterion => new { criterion.JobId, criterion.IsActive });
    }
}
