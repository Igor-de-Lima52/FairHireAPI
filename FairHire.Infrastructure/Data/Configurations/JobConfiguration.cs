using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class JobConfiguration : IEntityTypeConfiguration<Job>
{
    public void Configure(EntityTypeBuilder<Job> builder)
    {
        builder.ToTable("Jobs", table =>
        {
            table.HasCheckConstraint(
                "CK_Jobs_Status",
                "[Status] IN ('Draft', 'Open', 'Paused', 'Closed', 'Archived')");
        });
        builder.HasKey(job => job.Id);
        builder.Property(job => job.Id).ValueGeneratedNever();

        builder.Property(job => job.Title).IsRequired().HasMaxLength(200);
        builder.Property(job => job.Description).IsRequired().HasMaxLength(4000);
        builder.Property(job => job.Department).IsRequired().HasMaxLength(200);
        builder.Property(job => job.Location).IsRequired().HasMaxLength(200);
        builder.Property(job => job.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(job => job.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(job => job.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(job => job.Status);
        builder.HasIndex(job => new { job.Status, job.CreatedAt });

        builder.HasMany(job => job.SelectionCriteria)
            .WithOne()
            .HasForeignKey(criterion => criterion.JobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(job => job.SelectionCriteria)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
