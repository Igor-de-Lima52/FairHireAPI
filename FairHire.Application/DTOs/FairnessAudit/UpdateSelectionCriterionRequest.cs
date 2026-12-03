namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record UpdateSelectionCriterionRequest(
    Guid JobId,
    Guid CriterionId,
    string Name,
    decimal Weight,
    string? Description,
    bool IsActive,
    Guid ActorId);
