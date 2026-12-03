using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.ToTable("Candidates");
        builder.HasKey(candidate => candidate.Id);
        builder.Property(candidate => candidate.Id).ValueGeneratedNever();

        builder.Property(candidate => candidate.FullName).IsRequired().HasMaxLength(200);
        builder.Property(candidate => candidate.Email).IsRequired().HasMaxLength(320);
        builder.Property(candidate => candidate.Phone).HasMaxLength(30);
        builder.Property(candidate => candidate.CPF).HasMaxLength(14);
        builder.Property(candidate => candidate.Address).HasMaxLength(500);
        builder.Property(candidate => candidate.CreatedAt).HasColumnType("datetime2").IsRequired();
        builder.Property(candidate => candidate.UpdatedAt).HasColumnType("datetime2");

        builder.Property<string>("NormalizedEmail")
            .IsRequired()
            .HasMaxLength(320)
            .HasComputedColumnSql("UPPER(LTRIM(RTRIM([Email])))", stored: true);

        builder.Property<string?>("NormalizedCpf")
            .HasMaxLength(14)
            .HasComputedColumnSql(
                "REPLACE(REPLACE(REPLACE([CPF], '.', ''), '-', ''), ' ', '')",
                stored: true);

        builder.HasIndex("NormalizedEmail")
            .IsUnique()
            .HasDatabaseName("UX_Candidates_NormalizedEmail");

        builder.HasIndex("NormalizedCpf")
            .IsUnique()
            .HasFilter("[CPF] IS NOT NULL")
            .HasDatabaseName("UX_Candidates_NormalizedCpf");

        builder.HasIndex(candidate => candidate.CreatedAt);
    }
}
