using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Domain.Entities;

namespace FairHire.Application.Mapping;

public static class AuditLogMapper
{
    public static AuditLogDto ToDto(AuditLog auditLog)
    {
        ArgumentNullException.ThrowIfNull(auditLog);

        return new AuditLogDto(
            auditLog.Id,
            auditLog.ActorId,
            auditLog.Action,
            auditLog.EntityType,
            auditLog.EntityId,
            auditLog.Timestamp);
    }
}
