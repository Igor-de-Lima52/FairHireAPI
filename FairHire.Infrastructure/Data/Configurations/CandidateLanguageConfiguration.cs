using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateLanguageConfiguration : IEntityTypeConfiguration<CandidateLanguage>
{
    public void Configure(EntityTypeBuilder<CandidateLanguage> builder)
    {
        builder.ToTable("CandidateLanguages");
        builder.HasKey(language => language.Id);
        builder.Property(language => language.Id).ValueGeneratedNever();

        builder.Property(language => language.CandidateProfileId).IsRequired();
        builder.Property(language => language.Language).IsRequired().HasMaxLength(100);
        builder.Property(language => language.ProficiencyLevel).HasMaxLength(50);
    }
}
