namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record AuditLogDto(
    Guid Id,
    Guid ActorId,
    string Action,
    string EntityType,
    Guid EntityId,
    DateTime Timestamp);
