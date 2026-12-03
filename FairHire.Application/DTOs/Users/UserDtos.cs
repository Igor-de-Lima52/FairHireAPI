namespace FairHire.Application.DTOs.Users;

public sealed record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    DateTime? DeactivatedAtUtc);

public sealed record UserQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    bool? IsActive = null,
    string? Role = null);

public sealed record CreateUserRequest(
    Guid ActorId,
    string Email,
    string DisplayName,
    string Password,
    IReadOnlyCollection<string> Roles);

public sealed record UpdateUserRequest(
    Guid ActorId,
    Guid UserId,
    string DisplayName);

public sealed record UpdateUserRolesRequest(
    Guid ActorId,
    Guid UserId,
    IReadOnlyCollection<string> Roles);

public sealed record SetUserStatusRequest(
    Guid ActorId,
    Guid UserId,
    bool IsActive);

public sealed record ResetUserPasswordRequest(
    Guid ActorId,
    Guid UserId,
    string NewPassword);

public sealed record UserAccountRecord(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    DateTime? DeactivatedAtUtc);

public enum CredentialVerificationStatus
{
    Success,
    InvalidCredentials,
    Inactive,
    LockedOut
}

public sealed record CredentialVerificationResult(
    CredentialVerificationStatus Status,
    UserAccountRecord? User);
