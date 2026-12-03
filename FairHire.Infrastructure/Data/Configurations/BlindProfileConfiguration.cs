using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ApplicationEntity = FairHire.Domain.Entities.Application;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class BlindProfileConfiguration : IEntityTypeConfiguration<BlindProfile>
{
    public void Configure(EntityTypeBuilder<BlindProfile> builder)
    {
        builder.ToTable("BlindProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_BlindProfiles_EvaluationStatus",
                "[EvaluationStatus] IN ('Pending', 'InProgress', 'Completed')");

            table.HasCheckConstraint(
                "CK_BlindProfiles_YearsOfExperience",
                "[YearsOfExperience] >= 0");
        });
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).ValueGeneratedNever();

        builder.Property(profile => profile.ApplicationId).IsRequired();
        builder.Property(profile => profile.AnonymousCandidateCode).IsRequired().HasMaxLength(50);
        builder.Property(profile => profile.Education).HasMaxLength(200);
        builder.Property(profile => profile.YearsOfExperience).IsRequired();
        builder.Property(profile => profile.ProfessionalSummary).HasMaxLength(4000);
        builder.Property(profile => profile.EvaluationStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(profile => profile.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(profile => profile.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(profile => profile.ApplicationId)
            .IsUnique()
            .HasDatabaseName("UX_BlindProfiles_ApplicationId");

        builder.HasIndex(profile => profile.AnonymousCandidateCode)
            .IsUnique()
            .HasDatabaseName("UX_BlindProfiles_AnonymousCandidateCode");

        builder.HasIndex(profile => profile.EvaluationStatus);

        builder.HasOne<ApplicationEntity>()
            .WithOne()
            .HasForeignKey<BlindProfile>(profile => profile.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(profile => profile.Skills)
            .WithOne()
            .HasForeignKey(skill => skill.BlindProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Skills)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(profile => profile.Certifications)
            .WithOne()
            .HasForeignKey(certification => certification.BlindProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Certifications)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(profile => profile.Languages)
            .WithOne()
            .HasForeignKey(language => language.BlindProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Languages)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
