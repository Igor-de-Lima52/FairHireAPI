namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record CreateSelectionCriterionRequest(
    Guid JobId,
    string Name,
    decimal Weight,
    string? Description,
    bool IsActive,
    Guid ActorId);
