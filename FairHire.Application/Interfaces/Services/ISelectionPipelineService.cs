using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Domain.Enums;

namespace FairHire.Application.Interfaces.Services;

public interface ISelectionPipelineService
{
    Task<PipelineEventDto> AdvanceStageAsync(
        Guid applicationId,
        ApplicationStage newStage,
        Guid changedBy,
        CancellationToken cancellationToken = default);

    Task<PipelineEventDto> AdvanceStageAsync(
        AdvanceApplicationStageRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PipelineEventDto>> GetPipelineHistoryAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ApplicationSummaryDto>> GetPipelineAsync(
        PipelineListRequest request,
        CancellationToken cancellationToken = default);

    Task<PipelineMetricsDto> GetPipelineMetricsAsync(
        CancellationToken cancellationToken = default);
}
