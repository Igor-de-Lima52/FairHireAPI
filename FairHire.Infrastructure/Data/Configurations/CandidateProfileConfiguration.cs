using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateProfileConfiguration : IEntityTypeConfiguration<CandidateProfile>
{
    public void Configure(EntityTypeBuilder<CandidateProfile> builder)
    {
        builder.ToTable("CandidateProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateProfiles_YearsOfExperience",
                "[YearsOfExperience] >= 0");
        });
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).ValueGeneratedNever();

        builder.Property(profile => profile.CandidateId).IsRequired();
        builder.Property(profile => profile.Education).HasMaxLength(200);
        builder.Property(profile => profile.YearsOfExperience).IsRequired();
        builder.Property(profile => profile.ProfessionalSummary).HasMaxLength(4000);
        builder.Property(profile => profile.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(profile => profile.UpdatedAt).HasColumnType("datetime2");

        builder.HasIndex(profile => profile.CandidateId)
            .IsUnique()
            .HasDatabaseName("UX_CandidateProfiles_CandidateId");

        builder.HasOne<Candidate>()
            .WithOne()
            .HasForeignKey<CandidateProfile>(profile => profile.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(profile => profile.Skills)
            .WithOne()
            .HasForeignKey(skill => skill.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Skills)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(profile => profile.Certifications)
            .WithOne()
            .HasForeignKey(certification => certification.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Certifications)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(profile => profile.Languages)
            .WithOne()
            .HasForeignKey(language => language.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.Languages)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
