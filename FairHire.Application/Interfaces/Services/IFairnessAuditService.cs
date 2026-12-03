using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.FairnessAudit;

namespace FairHire.Application.Interfaces.Services;

public interface IFairnessAuditService
{
    Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> AuditSelectionCriteriaAsync(
        FairnessAuditRequest request,
        CancellationToken cancellationToken = default);

    Task<SelectionCriterionDto> CreateCriterionAsync(
        CreateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SelectionCriterionDto>> GetCriteriaAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<SelectionCriterionDto> UpdateCriterionAsync(
        UpdateSelectionCriterionRequest request,
        CancellationToken cancellationToken = default);

    Task<DisparityIndicatorsDto> GetDisparityIndicatorsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default);
}
