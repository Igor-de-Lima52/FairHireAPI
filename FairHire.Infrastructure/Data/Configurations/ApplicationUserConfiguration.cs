using FairHire.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(user => user.IsActive)
            .IsRequired();

        builder.Property(user => user.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(user => user.LastLoginAtUtc)
            .HasColumnType("datetime2");

        builder.Property(user => user.DeactivatedAtUtc)
            .HasColumnType("datetime2");

        builder.HasIndex(user => user.IsActive);
    }
}
