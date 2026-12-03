using FairHire.API.Authentication;
using FairHire.API.Extensions;
using FairHire.API.Models.Requests;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.BlindScreening;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.API.Controllers;

/// <summary>
/// Blind candidate-profile and competency-evaluation endpoints.
/// </summary>
/// <remarks>
/// Profiles expose only an anonymous candidate code and job context, never candidate identity.
/// Free-text evaluation feedback is redacted for likely PII before persistence. Creating a profile
/// for an application that already has one is idempotent and returns the existing profile with 200.
/// </remarks>
[ApiController]
[Route("api/blind-profiles")]
public sealed class BlindScreeningController : ControllerBase
{
    private readonly IBlindScreeningService _blindScreeningService;

    public BlindScreeningController(IBlindScreeningService blindScreeningService)
    {
        _blindScreeningService = blindScreeningService ?? throw new ArgumentNullException(nameof(blindScreeningService));
    }

    /// <summary>
    /// Creates a blind profile for an application, or returns the existing profile.
    /// </summary>
    /// <remarks>
    /// The profile contains a generated anonymous candidate code and no name, email, phone, address,
    /// or other direct candidate identifiers.
    /// </remarks>
    /// <param name="request">The application to create a blind profile for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">A new blind profile was created.</response>
    /// <response code="200">The application already has a blind profile; that profile is returned.</response>
    /// <response code="404">The application does not exist.</response>
    [HttpPost]
    [Authorize(Policy = AppPolicies.BlindScreeningEvaluate)]
    [ProducesResponseType(typeof(BlindProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BlindProfileDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BlindProfileDto>> Create(
        [FromBody] CreateBlindProfileApiRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = User.GetUserId();
        var result = await _blindScreeningService.CreateBlindProfileWithResultAsync(
            new CreateBlindProfileRequest(request.ApplicationId, actorId),
            cancellationToken);

        if (result.WasCreated)
        {
            return CreatedAtAction(
                nameof(GetByApplicationId),
                new { applicationId = result.Profile.ApplicationId },
                result.Profile);
        }

        return Ok(result.Profile);
    }

    /// <summary>
    /// Returns the blind profile for an application.
    /// </summary>
    /// <param name="applicationId">The application identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The blind profile.</response>
    /// <response code="404">No blind profile exists for the application.</response>
    [HttpGet("{applicationId:guid}")]
    [Authorize(Policy = AppPolicies.BlindScreeningRead)]
    [ProducesResponseType(typeof(BlindProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BlindProfileDto>> GetByApplicationId(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        var profile = await _blindScreeningService.GetBlindProfileAsync(applicationId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    /// <summary>
    /// Returns a paged list of blind profiles with an optional evaluation-state filter.
    /// </summary>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20.</param>
    /// <param name="status">Optional evaluation status filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A paged blind-profile list.</response>
    [HttpGet]
    [Authorize(Policy = AppPolicies.BlindScreeningRead)]
    [ProducesResponseType(typeof(PagedResult<BlindProfileDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BlindProfileDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationRequest.DefaultPageSize,
        [FromQuery] EvaluationStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _blindScreeningService.ListBlindProfilesAsync(
            new PaginationRequest { Page = page, PageSize = pageSize },
            status,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Submits a competency evaluation for a blind profile.
    /// </summary>
    /// <remarks>
    /// Each score must be between 0 and 10. The overall score is computed by the service. Feedback is
    /// optional and is redacted for likely PII before storage.
    /// </remarks>
    /// <param name="applicationId">The application whose blind profile is being evaluated.</param>
    /// <param name="request">The four competency scores and optional feedback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">The evaluation was created.</response>
    /// <response code="400">A score is out of range or the request failed validation.</response>
    /// <response code="404">The application or blind profile does not exist.</response>
    [HttpPost("{applicationId:guid}/evaluations")]
    [Authorize(Policy = AppPolicies.BlindScreeningEvaluate)]
    [ProducesResponseType(typeof(CandidateEvaluationDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CandidateEvaluationDto>> SubmitEvaluation(
        Guid applicationId,
        [FromBody] SubmitEvaluationApiRequest request,
        CancellationToken cancellationToken)
    {
        var evaluation = await _blindScreeningService.SubmitEvaluationAsync(
            new SubmitEvaluationRequest(
                applicationId,
                User.GetUserId(),
                request.TechnicalScore,
                request.ExperienceScore,
                request.ProblemSolvingScore,
                request.CommunicationScore,
                request.Feedback),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetByApplicationId),
            new { applicationId },
            evaluation);
    }
}
