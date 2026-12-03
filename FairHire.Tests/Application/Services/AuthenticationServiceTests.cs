using FairHire.Application.Common;
using FairHire.Application.Common.Exceptions;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Services;
using FairHire.Application.Validators.Authentication;
using FairHire.Tests.Helpers;

namespace FairHire.Tests.Application.Services;

public sealed class AuthenticationServiceTests
{
    [Fact]
    public async Task Login_WhenCredentialsAreRejected_ReturnsGenericErrorWithoutIssuingTokens()
    {
        var store = new FakeUserAccountStore
        {
            VerifyResult = new CredentialVerificationResult(
                CredentialVerificationStatus.InvalidCredentials,
                null)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var tokenIssuer = new FakeAccessTokenIssuer();
        var service = CreateService(store: store, refreshStore: refreshStore, tokenIssuer: tokenIssuer);

        var result = await service.LoginAsync(new LoginRequest("user@example.com", "CorrectHorse!123"));

        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_credentials", result.ErrorCode);
        Assert.Null(result.User);
        Assert.Null(result.Tokens);
        Assert.Empty(refreshStore.CreateCalls);
        Assert.Null(tokenIssuer.LastUserId);
    }

    [Theory]
    [InlineData(CredentialVerificationStatus.Inactive)]
    [InlineData(CredentialVerificationStatus.LockedOut)]
    public async Task Login_WhenAccountIsUnavailable_ReturnsGenericError(
        CredentialVerificationStatus status)
    {
        var store = new FakeUserAccountStore
        {
            VerifyResult = new CredentialVerificationResult(status, null)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var tokenIssuer = new FakeAccessTokenIssuer();
        var service = CreateService(store, refreshStore, tokenIssuer);

        var result = await service.LoginAsync(new LoginRequest("user@example.com", "CorrectHorse!123"));

        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_credentials", result.ErrorCode);
        Assert.Null(result.Tokens);
        Assert.Null(store.LastUpdatedLastLoginUserId);
        Assert.Empty(refreshStore.CreateCalls);
        Assert.Null(tokenIssuer.LastUserId);
    }

    [Fact]
    public async Task Login_WithInvalidRequest_ThrowsValidationException()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.LoginAsync(new LoginRequest("not-an-email", string.Empty)));
    }

    [Fact]
    public async Task Login_WhenSuccessful_IssuesTokensAndUpdatesLastLogin()
    {
        var user = FakeUserAccountStore.CreateRecord(
            email: "user@fairhire.test",
            roles: [AppRoles.Auditor, AppRoles.HRManager]);
        var store = new FakeUserAccountStore
        {
            VerifyResult = new CredentialVerificationResult(CredentialVerificationStatus.Success, user)
        };
        var refreshStore = new FakeRefreshTokenStore();
        var tokenIssuer = new FakeAccessTokenIssuer();
        var service = CreateService(store, refreshStore, tokenIssuer);

        var result = await service.LoginAsync(new LoginRequest("user@fairhire.test", "CorrectHorse!123"));

        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorCode);
        Assert.Equal(user.Id, result.User!.UserId);
        Assert.Equal("access-token", result.Tokens!.AccessToken);
        Assert.Equal("refresh-token", result.Tokens.RefreshToken);
        Assert.Equal("user@fairhire.test", store.LastVerifiedEmail);
        Assert.Equal(user.Id, store.LastUpdatedLastLoginUserId);
        Assert.NotNull(store.LastUpdatedLastLoginTimestamp);
        Assert.Equal(user.Id, tokenIssuer.LastUserId);
        Assert.Equal(user.Roles, tokenIssuer.LastRoles);
        var createCall = Assert.Single(refreshStore.CreateCalls);
        Assert.Equal(user.Id, createCall.UserId);
        Assert.Equal(TimeSpan.FromDays(7), createCall.Lifetime);
    }

    [Fact]
    public async Task Refresh_WhenRotationFails_ReturnsGenericError()
    {
        var service = CreateService(refreshStore: new FakeRefreshTokenStore
        {
            RotateResult = new RefreshTokenRotationResult(RefreshTokenRotationStatus.Invalid, null, null)
        });

        var result = await service.RefreshAsync(new RefreshTokenRequest("raw-token"));

        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_refresh_token", result.ErrorCode);
        Assert.Null(result.Tokens);
    }

    [Fact]
    public async Task Refresh_WhenUserIsInactive_RevokesTokensAndReturnsGenericError()
    {
        var userId = Guid.NewGuid();
        var refreshStore = new FakeRefreshTokenStore
        {
            RotateResult = new RefreshTokenRotationResult(
                RefreshTokenRotationStatus.Success,
                userId,
                new IssuedRefreshToken("replacement", DateTime.UtcNow.AddDays(7)))
        };
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, isActive: false)
        };
        var service = CreateService(store, refreshStore);

        var result = await service.RefreshAsync(new RefreshTokenRequest("raw-token"));

        Assert.False(result.IsSuccess);
        Assert.Equal("invalid_refresh_token", result.ErrorCode);
        var revoke = Assert.Single(refreshStore.RevokeAllCalls);
        Assert.Equal(userId, revoke.UserId);
        Assert.Equal("AccountUnavailable", revoke.Reason);
    }

    [Fact]
    public async Task Refresh_WhenSuccessful_ReturnsRotatedPairForActiveUser()
    {
        var userId = Guid.NewGuid();
        var refreshStore = new FakeRefreshTokenStore
        {
            RotateResult = new RefreshTokenRotationResult(
                RefreshTokenRotationStatus.Success,
                userId,
                new IssuedRefreshToken("replacement", DateTime.UtcNow.AddDays(7)))
        };
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId, roles: [AppRoles.Admin])
        };
        var tokenIssuer = new FakeAccessTokenIssuer();
        var service = CreateService(store, refreshStore, tokenIssuer);

        var result = await service.RefreshAsync(new RefreshTokenRequest("  raw-token  "));

        Assert.True(result.IsSuccess);
        Assert.Equal("access-token", result.Tokens!.AccessToken);
        Assert.Equal("replacement", result.Tokens.RefreshToken);
        Assert.Equal("raw-token", Assert.Single(refreshStore.RotateCalls).RawToken);
        Assert.Equal(userId, tokenIssuer.LastUserId);
        Assert.Contains(AppRoles.Admin, tokenIssuer.LastRoles!);
    }

    [Fact]
    public async Task Logout_RevokesTrimmedRefreshTokenWithAuditReason()
    {
        var refreshStore = new FakeRefreshTokenStore();
        var service = CreateService(refreshStore: refreshStore);

        await service.LogoutAsync(new LogoutRequest("  raw-token  "));

        var revoke = Assert.Single(refreshStore.RevokeCalls);
        Assert.Equal("raw-token", revoke.RawToken);
        Assert.Equal("Logout", revoke.Reason);
    }

    [Fact]
    public async Task ChangePassword_WhenUserDoesNotExist_ThrowsNotFound()
    {
        var service = CreateService(store: new FakeUserAccountStore());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ChangePasswordAsync(new ChangePasswordRequest(
                Guid.NewGuid(),
                "CurrentPassword!123",
                "NewPassword!456")));
    }

    [Fact]
    public async Task ChangePassword_WhenCurrentPasswordIsWrong_ThrowsValidationWithoutRevokingTokens()
    {
        var userId = Guid.NewGuid();
        var refreshStore = new FakeRefreshTokenStore();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId),
            ChangePasswordResult = false
        };
        var service = CreateService(store, refreshStore);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.ChangePasswordAsync(new ChangePasswordRequest(
                userId,
                "CurrentPassword!123",
                "NewPassword!456")));

        Assert.Contains("currentPassword", exception.Errors.Keys);
        Assert.Empty(refreshStore.RevokeAllCalls);
    }

    [Fact]
    public async Task ChangePassword_WhenSuccessful_RevokesTokensAndWritesAuditLog()
    {
        var userId = Guid.NewGuid();
        var refreshStore = new FakeRefreshTokenStore();
        var auditRepository = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var store = new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(userId)
        };
        var service = CreateService(
            store,
            refreshStore,
            auditLogRepository: auditRepository,
            unitOfWork: unitOfWork);

        await service.ChangePasswordAsync(new ChangePasswordRequest(
            userId,
            "CurrentPassword!123",
            "NewPassword!456"));

        var revoke = Assert.Single(refreshStore.RevokeAllCalls);
        Assert.Equal(userId, revoke.UserId);
        Assert.Equal("PasswordChanged", revoke.Reason);
        var auditLog = Assert.Single(auditRepository.AuditLogs);
        Assert.Equal(userId, auditLog.ActorId);
        Assert.Equal("UserPasswordChanged", auditLog.Action);
        Assert.Equal("ApplicationUser", auditLog.EntityType);
        Assert.DoesNotContain("Password!456", auditLog.Details);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task GetCurrentUser_WhenAccountIsInactive_ReturnsNull()
    {
        var service = CreateService(store: new FakeUserAccountStore
        {
            FindByIdResult = FakeUserAccountStore.CreateRecord(isActive: false)
        });

        var result = await service.GetCurrentUserAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    private static AuthenticationService CreateService(
        FakeUserAccountStore? store = null,
        FakeRefreshTokenStore? refreshStore = null,
        FakeAccessTokenIssuer? tokenIssuer = null,
        FakeAuditLogRepository? auditLogRepository = null,
        FakeUnitOfWork? unitOfWork = null)
    {
        return new AuthenticationService(
            store ?? new FakeUserAccountStore(),
            refreshStore ?? new FakeRefreshTokenStore(),
            tokenIssuer ?? new FakeAccessTokenIssuer(),
            auditLogRepository ?? new FakeAuditLogRepository(),
            unitOfWork ?? new FakeUnitOfWork(),
            new AuthenticationOptions(),
            new LoginRequestValidator(),
            new RefreshTokenRequestValidator(),
            new LogoutRequestValidator(),
            new ChangePasswordRequestValidator());
    }
}
