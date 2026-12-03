using FairHire.Domain.Enums;

namespace FairHire.Application.DTOs.SelectionPipeline;

public sealed record PipelineListRequest(
    int Page = 1,
    int PageSize = 20,
    ApplicationStage? Stage = null,
    ApplicationStatus? Status = null,
    Guid? JobId = null);
