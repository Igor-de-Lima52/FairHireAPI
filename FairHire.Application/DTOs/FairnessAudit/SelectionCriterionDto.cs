namespace FairHire.Application.DTOs.FairnessAudit;

public sealed record SelectionCriterionDto(
    Guid Id,
    Guid JobId,
    string Name,
    string? Description,
    decimal Weight,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
