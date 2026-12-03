using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateCertificationConfiguration : IEntityTypeConfiguration<CandidateCertification>
{
    public void Configure(EntityTypeBuilder<CandidateCertification> builder)
    {
        builder.ToTable("CandidateCertifications", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateCertifications_Dates",
                "[ExpiresAt] IS NULL OR [IssuedAt] IS NULL OR [ExpiresAt] >= [IssuedAt]");
        });
        builder.HasKey(certification => certification.Id);
        builder.Property(certification => certification.Id).ValueGeneratedNever();

        builder.Property(certification => certification.CandidateProfileId).IsRequired();
        builder.Property(certification => certification.Name).IsRequired().HasMaxLength(200);
        builder.Property(certification => certification.Issuer).HasMaxLength(200);
        builder.Property(certification => certification.IssuedAt).HasColumnType("datetime2");
        builder.Property(certification => certification.ExpiresAt).HasColumnType("datetime2");
    }
}
