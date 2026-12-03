using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class BlindProfileLanguageConfiguration : IEntityTypeConfiguration<BlindProfileLanguage>
{
    public void Configure(EntityTypeBuilder<BlindProfileLanguage> builder)
    {
        builder.ToTable("BlindProfileLanguages");
        builder.HasKey(language => language.Id);
        builder.Property(language => language.Id).ValueGeneratedNever();

        builder.Property(language => language.BlindProfileId).IsRequired();
        builder.Property(language => language.Language).IsRequired().HasMaxLength(100);
        builder.Property(language => language.ProficiencyLevel).HasMaxLength(50);
    }
}
