using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.DiversityAnalytics;

namespace FairHire.Application.Interfaces.Services;

public interface IDiversityAnalyticsService
{
    Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, double>> GetFunnelDiversityMetricsAsync(
        DiversityMetricsRequest request,
        CancellationToken cancellationToken = default);

    Task<DiversityFunnelReportDto> GetFunnelReportAsync(
        Guid? jobId,
        CancellationToken cancellationToken = default);

    Task<DiversityComparisonDto> GetComparisonAsync(
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<DiversityMetricEntryDto>> GetReportAsync(
        DiversityReportRequest request,
        CancellationToken cancellationToken = default);
}
