using FairHire.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FairHire.Infrastructure.Data.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs", "audit");
        builder.HasKey(auditLog => auditLog.Id);
        builder.Property(auditLog => auditLog.Id).ValueGeneratedNever();

        builder.Property(auditLog => auditLog.ActorId).IsRequired();
        builder.Property(auditLog => auditLog.Action).IsRequired().HasMaxLength(200);
        builder.Property(auditLog => auditLog.EntityType).IsRequired().HasMaxLength(200);
        builder.Property(auditLog => auditLog.EntityId).IsRequired();
        builder.Property(auditLog => auditLog.Timestamp).HasColumnType("datetime2").IsRequired();
        builder.Property(auditLog => auditLog.Details).HasMaxLength(4000);

        builder.HasIndex(auditLog => new { auditLog.EntityType, auditLog.EntityId, auditLog.Timestamp });
        builder.HasIndex(auditLog => auditLog.ActorId);
        builder.HasIndex(auditLog => auditLog.Timestamp);
    }
}
