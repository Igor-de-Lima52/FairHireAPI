using FairHire.Application.Common;
using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Interfaces.Services;

namespace FairHire.Tests.Helpers;

public sealed class FakeUserAccountStore : IUserAccountStore
{
    public CredentialVerificationResult VerifyResult { get; set; } =
        new(CredentialVerificationStatus.InvalidCredentials, null);

    public UserAccountRecord? FindByIdResult { get; set; }

    public PagedResult<UserAccountRecord> PagedResult { get; set; } =
        new(Array.Empty<UserAccountRecord>(), 1, 20, 0);

    public UserAccountRecord CreateResult { get; set; } = CreateRecord();

    public UserAccountRecord? UpdateDisplayNameResult { get; set; }

    public UserAccountRecord? ReplaceRolesResult { get; set; }

    public UserAccountRecord? SetActiveResult { get; set; }

    public bool ChangePasswordResult { get; set; } = true;

    public int CountActiveAdminsResult { get; set; }

    public bool IsLastActiveAdminResult { get; set; }

    public string? LastVerifiedEmail { get; private set; }

    public string? LastVerifiedPassword { get; private set; }

    public Guid? LastFindById { get; private set; }

    public Guid? LastUpdatedLastLoginUserId { get; private set; }

    public DateTime? LastUpdatedLastLoginTimestamp { get; private set; }

    public UserQuery? LastQuery { get; private set; }

    public string? LastCreatedEmail { get; private set; }

    public string? LastCreatedDisplayName { get; private set; }

    public string? LastCreatedPassword { get; private set; }

    public IReadOnlyCollection<string>? LastCreatedRoles { get; private set; }

    public Guid? LastUpdatedDisplayNameUserId { get; private set; }

    public string? LastUpdatedDisplayName { get; private set; }

    public Guid? LastReplacedRolesUserId { get; private set; }

    public IReadOnlyCollection<string>? LastReplacedRoles { get; private set; }

    public Guid? LastSetActiveUserId { get; private set; }

    public bool? LastSetActiveValue { get; private set; }

    public Guid? LastResetPasswordUserId { get; private set; }

    public string? LastResetPassword { get; private set; }

    public Guid? LastChangePasswordUserId { get; private set; }

    public string? LastCurrentPassword { get; private set; }

    public string? LastNewPassword { get; private set; }

    public Task<CredentialVerificationResult> VerifyCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        LastVerifiedEmail = email;
        LastVerifiedPassword = password;
        return Task.FromResult(VerifyResult);
    }

    public Task<UserAccountRecord?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        LastFindById = userId;
        return Task.FromResult(FindByIdResult);
    }

    public Task UpdateLastLoginAsync(
        Guid userId,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default)
    {
        LastUpdatedLastLoginUserId = userId;
        LastUpdatedLastLoginTimestamp = timestampUtc;
        return Task.CompletedTask;
    }

    public Task<PagedResult<UserAccountRecord>> GetPagedAsync(
        UserQuery query,
        CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return Task.FromResult(PagedResult);
    }

    public Task<UserAccountRecord> CreateAsync(
        string email,
        string displayName,
        string password,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        LastCreatedEmail = email;
        LastCreatedDisplayName = displayName;
        LastCreatedPassword = password;
        LastCreatedRoles = roles;
        return Task.FromResult(CreateResult);
    }

    public Task<UserAccountRecord> UpdateDisplayNameAsync(
        Guid userId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        LastUpdatedDisplayNameUserId = userId;
        LastUpdatedDisplayName = displayName;
        return Task.FromResult(UpdateDisplayNameResult ?? CreateRecord(userId, displayName: displayName));
    }

    public Task<UserAccountRecord> ReplaceRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        LastReplacedRolesUserId = userId;
        LastReplacedRoles = roles;
        return Task.FromResult(ReplaceRolesResult ?? CreateRecord(userId, roles: roles));
    }

    public Task<UserAccountRecord> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        LastSetActiveUserId = userId;
        LastSetActiveValue = isActive;
        return Task.FromResult(SetActiveResult ?? CreateRecord(userId, isActive: isActive));
    }

    public Task ResetPasswordAsync(
        Guid userId,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        LastResetPasswordUserId = userId;
        LastResetPassword = newPassword;
        return Task.CompletedTask;
    }

    public Task<bool> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        LastChangePasswordUserId = userId;
        LastCurrentPassword = currentPassword;
        LastNewPassword = newPassword;
        return Task.FromResult(ChangePasswordResult);
    }

    public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(CountActiveAdminsResult);
    }

    public Task<bool> IsLastActiveAdminAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(IsLastActiveAdminResult);
    }

    public static UserAccountRecord CreateRecord(
        Guid? id = null,
        string email = "user@fairhire.test",
        string displayName = "Test User",
        bool isActive = true,
        IReadOnlyCollection<string>? roles = null,
        DateTime? lastLoginAtUtc = null,
        DateTime? deactivatedAtUtc = null)
    {
        return new UserAccountRecord(
            id ?? Guid.NewGuid(),
            email,
            displayName,
            isActive,
            roles ?? [AppRoles.Auditor],
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            lastLoginAtUtc,
            deactivatedAtUtc);
    }
}

public sealed class FakeRefreshTokenStore : IRefreshTokenStore
{
    public IssuedRefreshToken CreateResult { get; set; } = new(
        "refresh-token",
        DateTime.UtcNow.AddDays(7));

    public RefreshTokenRotationResult RotateResult { get; set; } = new(
        RefreshTokenRotationStatus.Invalid,
        null,
        null);

    public List<(Guid UserId, DateTime NowUtc, TimeSpan Lifetime)> CreateCalls { get; } = [];

    public List<(string RawToken, DateTime NowUtc, TimeSpan Lifetime)> RotateCalls { get; } = [];

    public List<(string RawToken, DateTime NowUtc, string Reason)> RevokeCalls { get; } = [];

    public List<(Guid UserId, DateTime NowUtc, string Reason)> RevokeAllCalls { get; } = [];

    public Task<IssuedRefreshToken> CreateAsync(
        Guid userId,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        CreateCalls.Add((userId, nowUtc, lifetime));
        return Task.FromResult(CreateResult);
    }

    public Task<RefreshTokenRotationResult> RotateAsync(
        string rawToken,
        DateTime nowUtc,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        RotateCalls.Add((rawToken, nowUtc, lifetime));
        return Task.FromResult(RotateResult);
    }

    public Task RevokeAsync(
        string rawToken,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default)
    {
        RevokeCalls.Add((rawToken, nowUtc, reason));
        return Task.CompletedTask;
    }

    public Task RevokeAllForUserAsync(
        Guid userId,
        DateTime nowUtc,
        string reason,
        CancellationToken cancellationToken = default)
    {
        RevokeAllCalls.Add((userId, nowUtc, reason));
        return Task.CompletedTask;
    }
}

public sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
{
    public AccessTokenResult Result { get; set; } = new(
        "access-token",
        DateTime.UtcNow.AddMinutes(15));

    public Guid? LastUserId { get; private set; }

    public IReadOnlyCollection<string>? LastRoles { get; private set; }

    public AccessTokenResult Issue(Guid userId, IEnumerable<string> roles)
    {
        LastUserId = userId;
        LastRoles = roles.ToArray();
        return Result;
    }
}
