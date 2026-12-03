using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class BlindProfileSkillConfiguration : IEntityTypeConfiguration<BlindProfileSkill>
{
    public void Configure(EntityTypeBuilder<BlindProfileSkill> builder)
    {
        builder.ToTable("BlindProfileSkills");
        builder.HasKey(skill => skill.Id);
        builder.Property(skill => skill.Id).ValueGeneratedNever();

        builder.Property(skill => skill.BlindProfileId).IsRequired();
        builder.Property(skill => skill.Name).IsRequired().HasMaxLength(200);
        builder.Property(skill => skill.ProficiencyLevel).HasMaxLength(50);
    }
}
