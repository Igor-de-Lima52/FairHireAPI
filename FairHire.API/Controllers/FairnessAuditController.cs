using FairHire.API.Authentication;
using FairHire.API.Extensions;
using FairHire.API.Models.Requests;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.FairnessAudit;
using FairHire.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.API.Controllers;

/// <summary>
/// Selection-criteria fairness review, disparity indicators, and audit-log queries.
/// </summary>
/// <remarks>
/// Criteria are weighted per job and must sum to 100% when active. The fairness audit is heuristic:
/// it returns human-readable findings and does not persist an audit snapshot or perform statistical
/// adverse-impact analysis. Audit-log queries are paged and filterable.
/// </remarks>
[ApiController]
[Route("api")]
public sealed class FairnessAuditController : ControllerBase
{
    private readonly IFairnessAuditService _fairnessAuditService;

    public FairnessAuditController(IFairnessAuditService fairnessAuditService)
    {
        _fairnessAuditService = fairnessAuditService ?? throw new ArgumentNullException(nameof(fairnessAuditService));
    }

    [HttpPost("jobs/{jobId:guid}/criteria")]
    [Authorize(Policy = AppPolicies.FairnessAuditWrite)]
    [ProducesResponseType(typeof(SelectionCriterionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SelectionCriterionDto>> CreateCriterion(
        Guid jobId,
        [FromBody] CreateCriterionApiRequest request,
        CancellationToken cancellationToken)
    {
        var criterion = await _fairnessAuditService.CreateCriterionAsync(
            new CreateSelectionCriterionRequest(
                jobId,
                request.Name,
                request.Weight,
                request.Description,
                request.IsActive,
                User.GetUserId()),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetCriteria),
            new { jobId },
            criterion);
    }

    [HttpGet("jobs/{jobId:guid}/criteria")]
    [Authorize(Policy = AppPolicies.FairnessAuditRead)]
    [ProducesResponseType(typeof(IReadOnlyCollection<SelectionCriterionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<SelectionCriterionDto>>> GetCriteria(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var criteria = await _fairnessAuditService.GetCriteriaAsync(jobId, cancellationToken);
        return Ok(criteria);
    }

    [HttpPut("jobs/{jobId:guid}/criteria/{criterionId:guid}")]
    [Authorize(Policy = AppPolicies.FairnessAuditWrite)]
    [ProducesResponseType(typeof(SelectionCriterionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SelectionCriterionDto>> UpdateCriterion(
        Guid jobId,
        Guid criterionId,
        [FromBody] UpdateCriterionApiRequest request,
        CancellationToken cancellationToken)
    {
        var criterion = await _fairnessAuditService.UpdateCriterionAsync(
            new UpdateSelectionCriterionRequest(
                jobId,
                criterionId,
                request.Name,
                request.Weight,
                request.Description,
                request.IsActive,
                User.GetUserId()),
            cancellationToken);

        return Ok(criterion);
    }

    [HttpPost("jobs/{jobId:guid}/fairness-audit")]
    [Authorize(Policy = AppPolicies.FairnessAuditRead)]
    [ProducesResponseType(typeof(IReadOnlyCollection<string>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<string>>> RunAudit(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var findings = await _fairnessAuditService.AuditSelectionCriteriaAsync(jobId, cancellationToken);
        return Ok(findings);
    }

    [HttpGet("jobs/{jobId:guid}/disparities")]
    [Authorize(Policy = AppPolicies.FairnessAuditRead)]
    [ProducesResponseType(typeof(DisparityIndicatorsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DisparityIndicatorsDto>> GetDisparities(
        Guid jobId,
        CancellationToken cancellationToken)
    {
        var indicators = await _fairnessAuditService.GetDisparityIndicatorsAsync(jobId, cancellationToken);
        return Ok(indicators);
    }

    [HttpGet("audit-logs")]
    [Authorize(Policy = AppPolicies.AuditLogsRead)]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
        [FromQuery] AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _fairnessAuditService.GetAuditLogsAsync(query, cancellationToken);
        return Ok(result);
    }
}
