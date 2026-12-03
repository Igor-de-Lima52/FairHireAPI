namespace FairHire.Application.DTOs.Authentication;

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthenticatedUser(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<string> Roles,
    bool IsActive);

public sealed record TokenPair(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc);

public sealed record LoginResult(
    bool IsSuccess,
    string? ErrorCode,
    AuthenticatedUser? User,
    TokenPair? Tokens);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record RefreshTokenResult(
    bool IsSuccess,
    string? ErrorCode,
    TokenPair? Tokens);

public sealed record LogoutRequest(string RefreshToken);

public sealed record ChangePasswordRequest(
    Guid UserId,
    string CurrentPassword,
    string NewPassword);
