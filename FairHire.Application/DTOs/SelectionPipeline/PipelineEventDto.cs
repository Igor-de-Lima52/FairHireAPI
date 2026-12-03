using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.SelectionPipeline;

public sealed record PipelineEventDto(
    Guid Id,
    Guid ApplicationId,
    ApplicationStage? PreviousStage,
    ApplicationStage NewStage,
    Guid ChangedBy,
    string? Reason,
    string? Notes,
    DateTime CreatedAt);
