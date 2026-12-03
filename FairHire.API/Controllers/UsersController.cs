using FairHire.API.Authentication;
using FairHire.API.Extensions;
using FairHire.API.Models.Requests;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FairHire.API.Controllers;

/// <summary>
/// Administrative user lifecycle endpoints.
/// </summary>
/// <remarks>
/// Every endpoint requires the UserManagement policy, which only the Admin role satisfies. An Admin
/// cannot deactivate or remove the Admin role from their own account, and the last active Admin cannot
/// be deactivated or demoted. All changes are written to the audit log.
/// </remarks>
[ApiController]
[Route("api/users")]
[Authorize(Policy = AppPolicies.UserManagement)]
public sealed class UsersController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;

    public UsersController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService ?? throw new ArgumentNullException(nameof(userManagementService));
    }

    /// <summary>
    /// Returns a paged, filterable list of users.
    /// </summary>
    /// <remarks>
    /// Results are ordered by email. Page size is validated against the shared pagination limits
    /// (default 20, maximum 100).
    /// </remarks>
    /// <param name="page">One-based page number. Defaults to 1.</param>
    /// <param name="pageSize">Page size. Defaults to 20.</param>
    /// <param name="search">Optional case-insensitive match on email or display name.</param>
    /// <param name="isActive">Optional active-state filter.</param>
    /// <param name="role">Optional exact role filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A paged user list.</response>
    /// <response code="400">Pagination or filter values are invalid.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? role = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _userManagementService.GetUsersAsync(
            new UserQuery(page, pageSize, search, isActive, role),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Returns a single user by identifier.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The requested user.</response>
    /// <response code="404">No user exists with the supplied identifier.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await _userManagementService.GetUserAsync(id, cancellationToken);

        return user is null ? NotFoundProblem() : Ok(user);
    }

    /// <summary>
    /// Creates a user with one or more supported roles.
    /// </summary>
    /// <remarks>
    /// Allowed roles are Recruiter, HRManager, Auditor, and Admin. The password must satisfy the
    /// configured Identity password policy. The Location header points to the new user.
    /// </remarks>
    /// <param name="request">The new user's email, display name, password, and roles.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">The user was created.</response>
    /// <response code="400">The request failed validation or the password violates policy.</response>
    /// <response code="409">A user with the same email already exists.</response>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Create(
        [FromBody] CreateUserApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.CreateUserAsync(
            new CreateUserRequest(
                User.GetUserId(),
                request.Email,
                request.DisplayName,
                request.Password,
                request.Roles),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
    }

    /// <summary>
    /// Updates a user's display name.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="request">The new display name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated user.</response>
    /// <response code="400">The display name is invalid.</response>
    /// <response code="404">No user exists with the supplied identifier.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> Update(
        Guid id,
        [FromBody] UpdateUserApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.UpdateUserAsync(
            new UpdateUserRequest(User.GetUserId(), id, request.DisplayName),
            cancellationToken);

        return user is null ? NotFoundProblem() : Ok(user);
    }

    /// <summary>
    /// Replaces a user's role collection.
    /// </summary>
    /// <remarks>
    /// An Admin cannot remove their own Admin role, and the last active Admin cannot lose the Admin
    /// role. Replacing roles revokes the user's active refresh tokens.
    /// </remarks>
    /// <param name="id">The user identifier.</param>
    /// <param name="request">The complete replacement role collection.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated user.</response>
    /// <response code="400">The role collection is empty, duplicated, or unsupported.</response>
    /// <response code="404">No user exists with the supplied identifier.</response>
    /// <response code="409">The change would remove the acting Admin's own role or demote the last active Admin.</response>
    [HttpPut("{id:guid}/roles")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> UpdateRoles(
        Guid id,
        [FromBody] UpdateUserRolesApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.ReplaceRolesAsync(
            new UpdateUserRolesRequest(User.GetUserId(), id, request.Roles),
            cancellationToken);

        return Ok(user);
    }

    /// <summary>
    /// Activates or deactivates a user account.
    /// </summary>
    /// <remarks>
    /// An Admin cannot deactivate their own account, and the last active Admin cannot be deactivated.
    /// Deactivation revokes the user's active refresh tokens.
    /// </remarks>
    /// <param name="id">The user identifier.</param>
    /// <param name="request">The desired active state.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated user.</response>
    /// <response code="400">The request failed validation.</response>
    /// <response code="404">No user exists with the supplied identifier.</response>
    /// <response code="409">The change would deactivate the acting Admin or the last active Admin.</response>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateUserStatusApiRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManagementService.SetStatusAsync(
            new SetUserStatusRequest(User.GetUserId(), id, request.IsActive),
            cancellationToken);

        return Ok(user);
    }

    /// <summary>
    /// Resets a user's password and revokes their active refresh tokens.
    /// </summary>
    /// <param name="id">The user identifier.</param>
    /// <param name="request">The new password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="204">The password was reset.</response>
    /// <response code="400">The new password violates the configured policy.</response>
    /// <response code="404">No user exists with the supplied identifier.</response>
    [HttpPost("{id:guid}/reset-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(
        Guid id,
        [FromBody] ResetUserPasswordApiRequest request,
        CancellationToken cancellationToken)
    {
        await _userManagementService.ResetPasswordAsync(
            new ResetUserPasswordRequest(User.GetUserId(), id, request.NewPassword),
            cancellationToken);

        return NoContent();
    }

    private ObjectResult NotFoundProblem()
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "User not found",
            Detail = "The requested user does not exist.",
            Instance = HttpContext.Request.Path
        };

        problem.Extensions["code"] = "user_not_found";

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status404NotFound,
            ContentTypes = { "application/problem+json" }
        };
    }
}
