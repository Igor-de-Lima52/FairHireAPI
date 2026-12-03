using FairHire.API.Configuration;
using FairHire.API.Extensions;
using FairHire.API.Models.Requests;
using FairHire.API.Models.Responses;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FairHire.API.Controllers;

/// <summary>
/// Authentication and current-account endpoints.
/// </summary>
/// <remarks>
/// Login, refresh, and logout are anonymous but rate limited. All other endpoints require a valid
/// bearer access token. Access tokens expire after 15 minutes; refresh tokens rotate on every use.
/// </remarks>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService ?? throw new ArgumentNullException(nameof(authenticationService));
    }

    /// <summary>
    /// Authenticates an active user and issues a new access/refresh token pair.
    /// </summary>
    /// <remarks>
    /// Requests are limited to 5 attempts per 10 minutes per client IP. A failed login returns a
    /// generic 401 response and does not reveal whether the email exists. Five consecutive password
    /// failures lock the account for 15 minutes.
    /// </remarks>
    /// <param name="request">The user's email and password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Authentication succeeded. The refresh token is returned once and must be stored by the client.</response>
    /// <response code="401">The credentials are invalid or the account cannot authenticate.</response>
    /// <response code="429">The login rate limit was exceeded.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingConfiguration.AuthPolicy)]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Login(
        [FromBody] LoginApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LoginAsync(
            new LoginRequest(request.Email, request.Password),
            cancellationToken);

        if (!result.IsSuccess || result.Tokens is null)
        {
            return AuthenticationProblem(
                StatusCodes.Status401Unauthorized,
                "Invalid credentials",
                "The email or password is incorrect.",
                result.ErrorCode ?? "invalid_credentials");
        }

        return Ok(ToResponse(result.Tokens));
    }

    /// <summary>
    /// Rotates a refresh token and issues a new access/refresh token pair.
    /// </summary>
    /// <remarks>
    /// Each refresh token is single-use. Reuse of an already-rotated token is treated as theft and
    /// revokes the user's active refresh tokens. Requests are limited to 30 per minute per client IP.
    /// </remarks>
    /// <param name="request">The current refresh token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The refresh token was valid and a new token pair was issued.</response>
    /// <response code="401">The refresh token is invalid, expired, revoked, or was reused.</response>
    /// <response code="429">The token rate limit was exceeded.</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingConfiguration.TokenPolicy)]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> Refresh(
        [FromBody] RefreshTokenApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RefreshAsync(
            new RefreshTokenRequest(request.RefreshToken),
            cancellationToken);

        if (!result.IsSuccess || result.Tokens is null)
        {
            return AuthenticationProblem(
                StatusCodes.Status401Unauthorized,
                "Invalid refresh token",
                "The refresh token is invalid or has expired.",
                result.ErrorCode ?? "invalid_refresh_token");
        }

        return Ok(ToResponse(result.Tokens));
    }

    /// <summary>
    /// Revokes the supplied refresh token.
    /// </summary>
    /// <remarks>
    /// Returns 204 even when the token is unknown so logout behavior does not disclose token state.
    /// Requests are limited to 30 per minute per client IP.
    /// </remarks>
    /// <param name="request">The refresh token to revoke.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="204">The logout request was accepted.</response>
    /// <response code="429">The token rate limit was exceeded.</response>
    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingConfiguration.TokenPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutApiRequest request,
        CancellationToken cancellationToken)
    {
        await _authenticationService.LogoutAsync(
            new LogoutRequest(request.RefreshToken),
            cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Changes the authenticated user's password.
    /// </summary>
    /// <remarks>
    /// The new password must satisfy the configured policy: at least 12 characters with upper-case,
    /// lower-case, digit, non-alphanumeric, and 4 unique characters. The current password is required.
    /// </remarks>
    /// <param name="request">The current and new passwords.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="204">The password was changed.</response>
    /// <response code="400">The current password is incorrect or the new password violates policy.</response>
    /// <response code="401">The bearer token is missing, invalid, or expired.</response>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordApiRequest request,
        CancellationToken cancellationToken)
    {
        await _authenticationService.ChangePasswordAsync(
            new ChangePasswordRequest(
                User.GetUserId(),
                request.CurrentPassword,
                request.NewPassword),
            cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Returns the authenticated user's identity, roles, and active state.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The current account profile.</response>
    /// <response code="401">The token is invalid or the account is no longer available.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthMeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthMeResponse>> Me(CancellationToken cancellationToken)
    {
        var user = await _authenticationService.GetCurrentUserAsync(
            User.GetUserId(),
            cancellationToken);

        if (user is null)
        {
            return AuthenticationProblem(
                StatusCodes.Status401Unauthorized,
                "Account unavailable",
                "The authenticated account is no longer available.",
                "account_unavailable");
        }

        return Ok(new AuthMeResponse(
            user.UserId,
            user.Email,
            user.DisplayName,
            user.Roles,
            user.IsActive));
    }

    private ObjectResult AuthenticationProblem(
        int statusCode,
        string title,
        string detail,
        string code)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = HttpContext.Request.Path
        };

        problem.Extensions["code"] = code;

        return new ObjectResult(problem)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };
    }

    private static TokenResponse ToResponse(TokenPair tokens)
    {
        return new TokenResponse(
            tokens.AccessToken,
            tokens.AccessTokenExpiresAtUtc,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAtUtc);
    }
}
