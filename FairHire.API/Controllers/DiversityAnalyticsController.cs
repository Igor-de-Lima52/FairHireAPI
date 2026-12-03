using FairHire.API.Authentication;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.DiversityAnalytics;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.API.Controllers;

/// <summary>
/// Consent-based diversity funnel, comparison, and report endpoints.
/// </summary>
/// <remarks>
/// Analytics use only candidates who consented to diversity-data processing. Any demographic group
/// smaller than 5 is suppressed and replaced by a suppression note, so individual responses cannot be
/// inferred. Requires the DiversityAnalytics policy.
/// </remarks>
[ApiController]
[Route("api")]
[Authorize(Policy = AppPolicies.DiversityAnalytics)]
public sealed class DiversityAnalyticsController : ControllerBase
{
    private readonly IDiversityAnalyticsService _diversityAnalyticsService;

    public DiversityAnalyticsController(IDiversityAnalyticsService diversityAnalyticsService)
    {
        _diversityAnalyticsService = diversityAnalyticsService ?? throw new ArgumentNullException(nameof(diversityAnalyticsService));
    }

    /// <summary>
    /// Returns the diversity funnel for a job, grouped by stage and demographic dimension.
    /// </summary>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The funnel report. Suppressed groups are marked and counted.</response>
    /// <response code="404">The job does not exist.</response>
    [HttpGet("jobs/{jobId:guid}/diversity/funnel")]
    [ProducesResponseType(typeof(DiversityFunnelReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiversityFunnelReportDto>> GetFunnel(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var report = await _diversityAnalyticsService.GetFunnelReportAsync(jobId, cancellationToken);
        return Ok(report);
    }

    /// <summary>
    /// Returns stage-by-stage diversity metrics with suppression metadata for a job.
    /// </summary>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The comparison report and minimum-group-size metadata.</response>
    /// <response code="404">The job does not exist.</response>
    [HttpGet("jobs/{jobId:guid}/diversity/comparison")]
    [ProducesResponseType(typeof(DiversityComparisonDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DiversityComparisonDto>> GetComparison(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var comparison = await _diversityAnalyticsService.GetComparisonAsync(jobId, cancellationToken);
        return Ok(comparison);
    }

    /// <summary>
    /// Returns a paged, stage-filterable diversity metric report for a required job.
    /// </summary>
    /// <param name="jobId">The job identifier. This query parameter is required and cannot be empty.</param>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20.</param>
    /// <param name="stage">Optional application-stage filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A paged diversity metric report.</response>
    /// <response code="400">The jobId is missing or pagination values are invalid.</response>
    /// <response code="404">The job does not exist.</response>
    [HttpGet("diversity/report")]
    [ProducesResponseType(typeof(PagedResult<DiversityMetricEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<DiversityMetricEntryDto>>> GetReport(
        [FromQuery] Guid jobId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationRequest.DefaultPageSize,
        [FromQuery] ApplicationStage? stage = null,
        CancellationToken cancellationToken = default)
    {
        if (jobId == Guid.Empty)
        {
            return BadRequest(new { error = "jobId is required." });
        }

        var result = await _diversityAnalyticsService.GetReportAsync(
            new DiversityReportRequest(jobId, page, pageSize, stage),
            cancellationToken);

        return Ok(result);
    }
}
