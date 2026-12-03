using FairHire.Application.DTOs.Authentication;

namespace FairHire.Application.Interfaces.Services;

public interface IAuthenticationService
{
    Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<RefreshTokenResult> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUser?> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
