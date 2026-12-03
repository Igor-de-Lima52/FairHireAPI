using FairHire.Application.Common;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Pagination;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Entities;
using FluentValidation;

namespace FairHire.Application.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly IUserAccountStore _userAccountStore;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<UserQuery> _queryValidator;
    private readonly IValidator<CreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRequest> _updateValidator;
    private readonly IValidator<UpdateUserRolesRequest> _rolesValidator;
    private readonly IValidator<SetUserStatusRequest> _statusValidator;
    private readonly IValidator<ResetUserPasswordRequest> _resetPasswordValidator;

    public UserManagementService(
        IUserAccountStore userAccountStore,
        IRefreshTokenStore refreshTokenStore,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IValidator<UserQuery> queryValidator,
        IValidator<CreateUserRequest> createValidator,
        IValidator<UpdateUserRequest> updateValidator,
        IValidator<UpdateUserRolesRequest> rolesValidator,
        IValidator<SetUserStatusRequest> statusValidator,
        IValidator<ResetUserPasswordRequest> resetPasswordValidator)
    {
        ArgumentNullException.ThrowIfNull(userAccountStore);
        ArgumentNullException.ThrowIfNull(refreshTokenStore);
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(queryValidator);
        ArgumentNullException.ThrowIfNull(createValidator);
        ArgumentNullException.ThrowIfNull(updateValidator);
        ArgumentNullException.ThrowIfNull(rolesValidator);
        ArgumentNullException.ThrowIfNull(statusValidator);
        ArgumentNullException.ThrowIfNull(resetPasswordValidator);

        _userAccountStore = userAccountStore;
        _refreshTokenStore = refreshTokenStore;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _queryValidator = queryValidator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _rolesValidator = rolesValidator;
        _statusValidator = statusValidator;
        _resetPasswordValidator = resetPasswordValidator;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await _queryValidator.EnsureValidAsync(query, cancellationToken);

        var result = await _userAccountStore.GetPagedAsync(query, cancellationToken);
        var items = result.Items.Select(ToDto).ToArray();

        return new PagedResult<UserDto>(
            items,
            result.Page,
            result.PageSize,
            result.TotalItems);
    }

    public async Task<UserDto> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userAccountStore.FindByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User", userId);
        }

        return ToDto(user);
    }

    public async Task<UserDto> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _createValidator.EnsureValidAsync(request, cancellationToken);

        var roles = NormalizeRoles(request.Roles);
        var user = await _userAccountStore.CreateAsync(
            request.Email.Trim(),
            request.DisplayName.Trim(),
            request.Password,
            roles,
            cancellationToken);

        await AddAuditAsync(
            request.ActorId,
            "UserCreated",
            user.Id,
            "User account created.",
            cancellationToken);

        return ToDto(user);
    }

    public async Task<UserDto> UpdateUserAsync(
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _updateValidator.EnsureValidAsync(request, cancellationToken);

        var existing = await _userAccountStore.FindByIdAsync(request.UserId, cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        var user = await _userAccountStore.UpdateDisplayNameAsync(
            request.UserId,
            request.DisplayName.Trim(),
            cancellationToken);

        await AddAuditAsync(
            request.ActorId,
            "UserUpdated",
            user.Id,
            "User display name updated.",
            cancellationToken);

        return ToDto(user);
    }

    public async Task<UserDto> ReplaceRolesAsync(
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _rolesValidator.EnsureValidAsync(request, cancellationToken);

        var existing = await _userAccountStore.FindByIdAsync(request.UserId, cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        var roles = NormalizeRoles(request.Roles);

        if (request.ActorId == request.UserId && !roles.Contains(AppRoles.Admin, StringComparer.Ordinal))
        {
            throw new ConflictException("You cannot remove your own Admin role.");
        }

        if (existing.IsActive &&
            existing.Roles.Contains(AppRoles.Admin, StringComparer.Ordinal) &&
            !roles.Contains(AppRoles.Admin, StringComparer.Ordinal) &&
            await _userAccountStore.IsLastActiveAdminAsync(request.UserId, cancellationToken))
        {
            throw new ConflictException("The last active Admin cannot lose the Admin role.");
        }

        var user = await _userAccountStore.ReplaceRolesAsync(
            request.UserId,
            roles,
            cancellationToken);

        await _refreshTokenStore.RevokeAllForUserAsync(
            request.UserId,
            DateTime.UtcNow,
            "RolesChanged",
            cancellationToken);

        await AddAuditAsync(
            request.ActorId,
            "UserRolesChanged",
            user.Id,
            "User roles updated.",
            cancellationToken);

        return ToDto(user);
    }

    public async Task<UserDto> SetStatusAsync(
        SetUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _statusValidator.EnsureValidAsync(request, cancellationToken);

        var existing = await _userAccountStore.FindByIdAsync(request.UserId, cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        if (!request.IsActive && request.ActorId == request.UserId)
        {
            throw new ConflictException("You cannot deactivate your own account.");
        }

        if (!request.IsActive &&
            existing.IsActive &&
            existing.Roles.Contains(AppRoles.Admin, StringComparer.Ordinal) &&
            await _userAccountStore.IsLastActiveAdminAsync(request.UserId, cancellationToken))
        {
            throw new ConflictException("The last active Admin cannot be deactivated.");
        }

        var user = await _userAccountStore.SetActiveAsync(
            request.UserId,
            request.IsActive,
            cancellationToken);

        if (!request.IsActive)
        {
            await _refreshTokenStore.RevokeAllForUserAsync(
                request.UserId,
                DateTime.UtcNow,
                "AccountDeactivated",
                cancellationToken);
        }

        await AddAuditAsync(
            request.ActorId,
            request.IsActive ? "UserActivated" : "UserDeactivated",
            user.Id,
            request.IsActive ? "User account activated." : "User account deactivated.",
            cancellationToken);

        return ToDto(user);
    }

    public async Task ResetPasswordAsync(
        ResetUserPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _resetPasswordValidator.EnsureValidAsync(request, cancellationToken);

        var existing = await _userAccountStore.FindByIdAsync(request.UserId, cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        await _userAccountStore.ResetPasswordAsync(
            request.UserId,
            request.NewPassword,
            cancellationToken);

        await _refreshTokenStore.RevokeAllForUserAsync(
            request.UserId,
            DateTime.UtcNow,
            "PasswordReset",
            cancellationToken);

        await AddAuditAsync(
            request.ActorId,
            "UserPasswordReset",
            request.UserId,
            "User password reset by an administrator.",
            cancellationToken);
    }

    private async Task AddAuditAsync(
        Guid actorId,
        string action,
        Guid userId,
        string details,
        CancellationToken cancellationToken)
    {
        var auditLog = AuditLog.Create(actorId, action, "ApplicationUser", userId, details);

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyCollection<string> NormalizeRoles(IEnumerable<string> roles)
    {
        return roles
            .Select(role => role.Trim())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(role => role, StringComparer.Ordinal)
            .ToArray();
    }

    private static UserDto ToDto(UserAccountRecord user)
    {
        return new UserDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.IsActive,
            user.Roles,
            user.CreatedAtUtc,
            user.LastLoginAtUtc,
            user.DeactivatedAtUtc);
    }
}
