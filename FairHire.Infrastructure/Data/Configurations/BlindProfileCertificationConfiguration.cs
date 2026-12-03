using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class BlindProfileCertificationConfiguration : IEntityTypeConfiguration<BlindProfileCertification>
{
    public void Configure(EntityTypeBuilder<BlindProfileCertification> builder)
    {
        builder.ToTable("BlindProfileCertifications");
        builder.HasKey(certification => certification.Id);
        builder.Property(certification => certification.Id).ValueGeneratedNever();

        builder.Property(certification => certification.BlindProfileId).IsRequired();
        builder.Property(certification => certification.Name).IsRequired().HasMaxLength(200);
        builder.Property(certification => certification.Issuer).HasMaxLength(200);
    }
}
