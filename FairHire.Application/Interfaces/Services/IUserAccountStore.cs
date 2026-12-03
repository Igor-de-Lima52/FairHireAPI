using FairHire.Application.Common.Pagination;
using FairHire.Application.DTOs.Users;

namespace FairHire.Application.Interfaces.Services;

public interface IUserAccountStore
{
    Task<CredentialVerificationResult> VerifyCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<UserAccountRecord?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task UpdateLastLoginAsync(
        Guid userId,
        DateTime timestampUtc,
        CancellationToken cancellationToken = default);

    Task<PagedResult<UserAccountRecord>> GetPagedAsync(
        UserQuery query,
        CancellationToken cancellationToken = default);

    Task<UserAccountRecord> CreateAsync(
        string email,
        string displayName,
        string password,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<UserAccountRecord> UpdateDisplayNameAsync(
        Guid userId,
        string displayName,
        CancellationToken cancellationToken = default);

    Task<UserAccountRecord> ReplaceRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<UserAccountRecord> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(
        Guid userId,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<bool> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);

    Task<bool> IsLastActiveAdminAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
