using FairHire.API.Authentication;
using FairHire.API.Extensions;
using FairHire.API.Models.Requests;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.SelectionPipeline;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.API.Controllers;

/// <summary>
/// Selection-stage transitions, pipeline listing, history, and conversion metrics.
/// </summary>
/// <remarks>
/// Stage changes follow an explicit transition table. Every accepted transition creates an
/// append-only pipeline event with the acting user, reason, notes, and timestamp.
/// </remarks>
[ApiController]
[Route("api")]
public sealed class SelectionPipelineController : ControllerBase
{
    private readonly ISelectionPipelineService _selectionPipelineService;

    public SelectionPipelineController(ISelectionPipelineService selectionPipelineService)
    {
        _selectionPipelineService = selectionPipelineService ?? throw new ArgumentNullException(nameof(selectionPipelineService));
    }

    /// <summary>
    /// Advances an application to a new selection stage.
    /// </summary>
    /// <remarks>
    /// Only transitions allowed by the pipeline state machine are accepted. Invalid transitions return
    /// 400. The response contains the created pipeline event and its Location header points to history.
    /// </remarks>
    /// <param name="applicationId">The application identifier.</param>
    /// <param name="request">The target stage, reason, and optional notes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">The stage transition was recorded.</response>
    /// <response code="400">The transition is not allowed or the request failed validation.</response>
    /// <response code="404">The application does not exist.</response>
    [HttpPost("applications/{applicationId:guid}/stage")]
    [Authorize(Policy = AppPolicies.SelectionPipeline)]
    [ProducesResponseType(typeof(PipelineEventDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PipelineEventDto>> AdvanceStage(
        Guid applicationId,
        [FromBody] AdvanceStageApiRequest request,
        CancellationToken cancellationToken)
    {
        var pipelineEvent = await _selectionPipelineService.AdvanceStageAsync(
            new AdvanceApplicationStageRequest(
                applicationId,
                request.NewStage,
                User.GetUserId(),
                request.Reason,
                request.Notes),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetHistory),
            new { applicationId },
            pipelineEvent);
    }

    /// <summary>
    /// Returns the append-only pipeline history for an application.
    /// </summary>
    /// <param name="applicationId">The application identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The application's pipeline events in chronological order.</response>
    [HttpGet("applications/{applicationId:guid}/history")]
    [Authorize(Policy = AppPolicies.SelectionPipeline)]
    [ProducesResponseType(typeof(IReadOnlyCollection<PipelineEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PipelineEventDto>>> GetHistory(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        var history = await _selectionPipelineService.GetPipelineHistoryAsync(applicationId, cancellationToken);
        return Ok(history);
    }

    /// <summary>
    /// Returns a paged list of applications with their current stage and status.
    /// </summary>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20.</param>
    /// <param name="stage">Optional current-stage filter.</param>
    /// <param name="status">Optional application-status filter.</param>
    /// <param name="jobId">Optional job filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A paged pipeline list.</response>
    [HttpGet("pipeline")]
    [Authorize(Policy = AppPolicies.PipelineMetrics)]
    [ProducesResponseType(typeof(PagedResult<ApplicationSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ApplicationSummaryDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] ApplicationStage? stage = null,
        [FromQuery] ApplicationStatus? status = null,
        [FromQuery] Guid? jobId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _selectionPipelineService.GetPipelineAsync(
            new PipelineListRequest(page, pageSize, stage, status, jobId),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns aggregate pipeline conversion metrics.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Counts and conversion rates by stage.</response>
    [HttpGet("pipeline/metrics")]
    [Authorize(Policy = AppPolicies.PipelineMetrics)]
    [ProducesResponseType(typeof(PipelineMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PipelineMetricsDto>> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _selectionPipelineService.GetPipelineMetricsAsync(cancellationToken);
        return Ok(metrics);
    }
}
