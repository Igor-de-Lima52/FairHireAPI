using FairHire.Application.Common.Exceptions;
using FairHire.Application.Common.Validation;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Repositories;
using FairHire.Application.Interfaces.Services;
using FairHire.Domain.Entities;
using FluentValidation;
using ApplicationValidationException = FairHire.Application.Common.Exceptions.ValidationException;

namespace FairHire.Application.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private const string InvalidCredentialsCode = "invalid_credentials";
    private const string InvalidRefreshTokenCode = "invalid_refresh_token";

    private readonly IUserAccountStore _userAccountStore;
    private readonly IRefreshTokenStore _refreshTokenStore;
    private readonly IAccessTokenIssuer _accessTokenIssuer;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AuthenticationOptions _options;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RefreshTokenRequest> _refreshValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;

    public AuthenticationService(
        IUserAccountStore userAccountStore,
        IRefreshTokenStore refreshTokenStore,
        IAccessTokenIssuer accessTokenIssuer,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        AuthenticationOptions options,
        IValidator<LoginRequest> loginValidator,
        IValidator<RefreshTokenRequest> refreshValidator,
        IValidator<LogoutRequest> logoutValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator)
    {
        ArgumentNullException.ThrowIfNull(userAccountStore);
        ArgumentNullException.ThrowIfNull(refreshTokenStore);
        ArgumentNullException.ThrowIfNull(accessTokenIssuer);
        ArgumentNullException.ThrowIfNull(auditLogRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(loginValidator);
        ArgumentNullException.ThrowIfNull(refreshValidator);
        ArgumentNullException.ThrowIfNull(logoutValidator);
        ArgumentNullException.ThrowIfNull(changePasswordValidator);

        _userAccountStore = userAccountStore;
        _refreshTokenStore = refreshTokenStore;
        _accessTokenIssuer = accessTokenIssuer;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _options = options;
        _loginValidator = loginValidator;
        _refreshValidator = refreshValidator;
        _logoutValidator = logoutValidator;
        _changePasswordValidator = changePasswordValidator;
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _loginValidator.EnsureValidAsync(request, cancellationToken);

        var verification = await _userAccountStore.VerifyCredentialsAsync(
            request.Email.Trim(),
            request.Password,
            cancellationToken);

        if (verification.Status != CredentialVerificationStatus.Success || verification.User is null)
        {
            return new LoginResult(false, InvalidCredentialsCode, null, null);
        }

        var user = verification.User;
        var now = DateTime.UtcNow;
        var accessToken = _accessTokenIssuer.Issue(user.Id, user.Roles);
        var refreshToken = await _refreshTokenStore.CreateAsync(
            user.Id,
            now,
            RefreshTokenLifetime,
            cancellationToken);

        await _userAccountStore.UpdateLastLoginAsync(user.Id, now, cancellationToken);

        return new LoginResult(
            true,
            null,
            ToAuthenticatedUser(user),
            new TokenPair(
                accessToken.Token,
                accessToken.ExpiresAtUtc,
                refreshToken.Token,
                refreshToken.ExpiresAtUtc));
    }

    public async Task<RefreshTokenResult> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _refreshValidator.EnsureValidAsync(request, cancellationToken);

        var now = DateTime.UtcNow;
        var rotation = await _refreshTokenStore.RotateAsync(
            request.RefreshToken.Trim(),
            now,
            RefreshTokenLifetime,
            cancellationToken);

        if (rotation.Status != RefreshTokenRotationStatus.Success ||
            rotation.UserId is null ||
            rotation.Token is null)
        {
            return new RefreshTokenResult(false, InvalidRefreshTokenCode, null);
        }

        var user = await _userAccountStore.FindByIdAsync(rotation.UserId.Value, cancellationToken);

        if (user is null || !user.IsActive)
        {
            await _refreshTokenStore.RevokeAllForUserAsync(
                rotation.UserId.Value,
                now,
                "AccountUnavailable",
                cancellationToken);

            return new RefreshTokenResult(false, InvalidRefreshTokenCode, null);
        }

        var accessToken = _accessTokenIssuer.Issue(user.Id, user.Roles);

        return new RefreshTokenResult(
            true,
            null,
            new TokenPair(
                accessToken.Token,
                accessToken.ExpiresAtUtc,
                rotation.Token.Token,
                rotation.Token.ExpiresAtUtc));
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _logoutValidator.EnsureValidAsync(request, cancellationToken);

        await _refreshTokenStore.RevokeAsync(
            request.RefreshToken.Trim(),
            DateTime.UtcNow,
            "Logout",
            cancellationToken);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _changePasswordValidator.EnsureValidAsync(request, cancellationToken);

        var user = await _userAccountStore.FindByIdAsync(request.UserId, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("User", request.UserId);
        }

        var changed = await _userAccountStore.ChangePasswordAsync(
            request.UserId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        if (!changed)
        {
            throw new ApplicationValidationException(
                "The current password is incorrect.",
                new Dictionary<string, string[]>
                {
                    ["currentPassword"] = ["The current password is incorrect."]
                });
        }

        var now = DateTime.UtcNow;
        await _refreshTokenStore.RevokeAllForUserAsync(
            request.UserId,
            now,
            "PasswordChanged",
            cancellationToken);

        var auditLog = AuditLog.Create(
            request.UserId,
            "UserPasswordChanged",
            "ApplicationUser",
            request.UserId,
            "Password changed.");

        await _auditLogRepository.AddAsync(auditLog, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthenticatedUser?> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userAccountStore.FindByIdAsync(userId, cancellationToken);

        return user is null || !user.IsActive ? null : ToAuthenticatedUser(user);
    }

    private TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(_options.RefreshTokenLifetimeDays);

    private static AuthenticatedUser ToAuthenticatedUser(UserAccountRecord user)
    {
        return new AuthenticatedUser(
            user.Id,
            user.Email,
            user.DisplayName,
            user.Roles,
            user.IsActive);
    }
}
