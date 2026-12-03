using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateSkillConfiguration : IEntityTypeConfiguration<CandidateSkill>
{
    public void Configure(EntityTypeBuilder<CandidateSkill> builder)
    {
        builder.ToTable("CandidateSkills");
        builder.HasKey(skill => skill.Id);
        builder.Property(skill => skill.Id).ValueGeneratedNever();

        builder.Property(skill => skill.CandidateProfileId).IsRequired();
        builder.Property(skill => skill.Name).IsRequired().HasMaxLength(200);
        builder.Property(skill => skill.ProficiencyLevel).HasMaxLength(50);
    }
}
