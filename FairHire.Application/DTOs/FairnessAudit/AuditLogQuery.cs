namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record AuditLogQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? ActorId = null,
    string? Action = null,
    string? EntityType = null,
    DateTime? From = null,
    DateTime? To = null);
