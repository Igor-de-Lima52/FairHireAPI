using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.SelectionPipeline;

public sealed record AdvanceApplicationStageRequest(
    Guid ApplicationId,
    ApplicationStage NewStage,
    Guid ChangedBy,
    string? Reason = null,
    string? Notes = null);
