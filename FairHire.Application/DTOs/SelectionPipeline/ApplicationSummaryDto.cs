using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.SelectionPipeline;

public sealed record ApplicationSummaryDto(
    Guid Id,
    Guid JobId,
    ApplicationStage CurrentStage,
    ApplicationStatus Status,
    DateTime AppliedAt,
    DateTime? UpdatedAt);
